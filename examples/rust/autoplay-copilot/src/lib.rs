//! AutoPlay Co-pilot (`Copilots/autoplay_copilot.wasm`): clean-room,
//! faction-agnostic WebAssembly player co-pilot (`vera:client@1.0`, RFC 0001
//! 0.6.7).
//!
//! Inspired by community AutoPlay work (`@HaoJun0823`). Assists a human player
//! through ordinary player orders when the match enables `AutomationAllowed`,
//! while respecting player control groups (`Prop::ControlGroup`), manual player
//! commands (`CommandIssuer::Player`, RFC 0.6.4), `client::rules_get` dynamic
//! discovery (RFC 0.6.6), and `client::budget_left()` throttling (RFC 0.6.3).
#![no_std]

mod harvest;

use core::cell::UnsafeCell;

use vera20k_sdk::client;
use vera20k_sdk::client::prelude::*;
use vera20k_sdk::{Category, Command, Event, Find, Mission, Op, Order, Relation};

/// Persistent settings use a version, task flags and an optional trailing edit marker.
const PREFS_KEY: &str = "prefs";
const PREFS_VERSION: u8 = 3;

const FLAG_MASTER: u8 = 1 << 0;
const FLAG_BASE: u8 = 1 << 1;
const FLAG_TRAIN: u8 = 1 << 2;
const FLAG_COMBAT: u8 = 1 << 3;
const FLAG_SUPERWEAPON: u8 = 1 << 4;
const TASK_FLAGS: u8 = FLAG_BASE | FLAG_TRAIN | FLAG_COMBAT | FLAG_SUPERWEAPON;

/// Idle combat units required before launching a coordinated attack wave.
const ATTACK_WAVE_SIZE: usize = 6;
/// Frames to leave manually commanded units untouched (30s at 15 FPS).
const MANUAL_HOLD_FRAMES: i32 = 450;

/// Minimum simulation frames between automated decision cycles (~1 second at 15 FPS).
const DECISION_INTERVAL: i32 = 15;
/// Cap automated orders per decision cycle to stay comfortably within the
/// client's order rate limit (backed off automatically on `RateLimited`).
const MAX_ORDERS_PER_CYCLE: u8 = 3;

/// Budget safety margin (out of 500,000 ops/frame for `Source::Player`).
const BUDGET_GUARD: i32 = 90_000;
const BUDGET_SCAN_GUARD: i32 = 60_000;

/// Factory kind indices for `Order::take_product`.
const KIND_INFANTRY: i64 = 2;
const KIND_VEHICLE: i64 = 3;
const KIND_AIRCRAFT: i64 = 5;

const MAX_TYPES: usize = 192;
const MAX_BAD_CELLS: usize = 24;
const MAX_MANUAL_HOLDS: usize = 256;
const MAX_REPAIR_TRACK: usize = 256;

// ------------------------------------------------------------ Single-threaded state

struct CellState<T>(UnsafeCell<T>);
unsafe impl<T> Sync for CellState<T> {}

impl<T> CellState<T> {
    const fn new(val: T) -> Self {
        Self(UnsafeCell::new(val))
    }

    #[allow(clippy::mut_from_ref)]
    fn get_mut(&self) -> &mut T {
        // Wasm execution is single-threaded per module instance.
        unsafe { &mut *self.0.get() }
    }
}

// ------------------------------------------------------------ Type catalog

const ROLE_MCV: u16 = 1 << 0;
const ROLE_CONYARD: u16 = 1 << 1;
const ROLE_POWER: u16 = 1 << 2;
const ROLE_REFINERY: u16 = 1 << 3;
const ROLE_BARRACKS: u16 = 1 << 4;
const ROLE_WAR_FACTORY: u16 = 1 << 5;
const ROLE_RADAR: u16 = 1 << 6;
const ROLE_TECH_LAB: u16 = 1 << 7;
const ROLE_AIRPAD: u16 = 1 << 8;
const ROLE_DEFENSE: u16 = 1 << 9;
const ROLE_SUPERWEAPON: u16 = 1 << 10;
const ROLE_HARVESTER: u16 = 1 << 11;
const ROLE_COMBAT: u16 = 1 << 12;
const ROLE_ANTI_AIR: u16 = 1 << 13;
const ROLE_WALL_OR_GATE: u16 = 1 << 14;

#[derive(Clone, Copy)]
struct TypeInfo {
    raw: i64,
    category: i8,
    roles: u16,
    cost: i32,
    power: i32,
    strength: i32,
    tech_level: i16,
}

impl TypeInfo {
    const EMPTY: Self = Self {
        raw: NO_HANDLE,
        category: -1,
        roles: 0,
        cost: 0,
        power: 0,
        strength: 0,
        tech_level: 0,
    };

    const fn has(&self, role: u16) -> bool {
        self.roles & role != 0
    }
}

#[derive(Clone, Copy)]
struct TimedHandle {
    handle: i64,
    until_frame: i32,
}

impl TimedHandle {
    const EMPTY: Self = Self {
        handle: NO_HANDLE,
        until_frame: 0,
    };
}

#[derive(Clone, Copy)]
struct Repair {
    building: i64,
    pending: bool,
}

struct CopilotState {
    flags: u8,
    settings_open: bool,
    prefs_dirty: bool,
    write_wait: f32,
    last_sim_frame: i32,
    backoff_until: i32,
    last_deploy_frame: i32,
    last_attack_frame: i32,
    next_storm_frame: i32,
    harvest_orders: harvest::HarvestOrders,
    last_place_cell: i64,
    base_cell: i64,
    train_cycle: u32,
    last_hud_key: u32,
    type_count: usize,
    types: [TypeInfo; MAX_TYPES],
    bad_cells: [TimedHandle; MAX_BAD_CELLS],
    manual_holds: [TimedHandle; MAX_MANUAL_HOLDS],
    repairs: [Repair; MAX_REPAIR_TRACK],
    repair_count: usize,
    repair_candidate: i64,
}

impl CopilotState {
    const fn new() -> Self {
        Self {
            flags: TASK_FLAGS,
            settings_open: false,
            prefs_dirty: false,
            write_wait: 0.0,
            last_sim_frame: -DECISION_INTERVAL,
            backoff_until: 0,
            last_deploy_frame: -120,
            last_attack_frame: 0,
            next_storm_frame: 0,
            harvest_orders: harvest::HarvestOrders::new(),
            last_place_cell: NO_HANDLE,
            base_cell: NO_HANDLE,
            train_cycle: 0,
            last_hud_key: u32::MAX,
            type_count: 0,
            types: [TypeInfo::EMPTY; MAX_TYPES],
            bad_cells: [TimedHandle::EMPTY; MAX_BAD_CELLS],
            manual_holds: [TimedHandle::EMPTY; MAX_MANUAL_HOLDS],
            repairs: [Repair {
                building: NO_HANDLE,
                pending: false,
            }; MAX_REPAIR_TRACK],
            repair_count: 0,
            repair_candidate: NO_HANDLE,
        }
    }

    const fn has_flag(&self, bit: u8) -> bool {
        self.flags & bit != 0
    }

    const fn master_on(&self) -> bool {
        self.has_flag(FLAG_MASTER)
    }

    const fn base_on(&self) -> bool {
        self.has_flag(FLAG_BASE)
    }

    const fn train_on(&self) -> bool {
        self.has_flag(FLAG_TRAIN)
    }

    const fn combat_on(&self) -> bool {
        self.has_flag(FLAG_COMBAT)
    }

    const fn superweapon_on(&self) -> bool {
        self.has_flag(FLAG_SUPERWEAPON)
    }

    fn finish_prefs(&mut self, dt: f32) {
        if self.prefs_dirty {
            self.prefs_dirty = false;
            self.write_wait = 1.1;
        } else if self.write_wait > 0.0 {
            self.write_wait -= dt;
            if self.write_wait <= 0.0 {
                // The host flushes at most once a second and skips identical writes.
                // Drop the edit marker once a burst of clicks has settled.
                let data = [PREFS_VERSION, self.flags & !FLAG_MASTER];
                let _ = Storage::write(PREFS_KEY, &data);
            }
        }
    }

    fn load_prefs(&mut self) {
        let mut buf = [0u8; 8];
        let Ok(bytes) = Storage::read(PREFS_KEY, &mut buf) else {
            return;
        };
        if bytes.len() >= 2 && bytes[0] == PREFS_VERSION {
            self.flags = bytes[1] & TASK_FLAGS;
        } else if bytes.len() >= 4 && bytes[0] == 2 {
            // Migrate v2 9-bit toggle layout into the simplified 4-toggle layout.
            let old = u16::from(bytes[1]) | (u16::from(bytes[2]) << 8);
            let mut flags = 0u8;
            if old & (1 << 0) != 0 {
                flags |= FLAG_MASTER;
            }
            if old & ((1 << 1) | (1 << 2) | (1 << 3) | (1 << 4)) != 0 {
                flags |= FLAG_BASE;
            }
            if old & (1 << 5) != 0 {
                flags |= FLAG_TRAIN;
            }
            if old & ((1 << 6) | (1 << 7)) != 0 {
                flags |= FLAG_COMBAT;
            }
            if old & (1 << 8) != 0 {
                flags |= FLAG_SUPERWEAPON;
            }
            self.flags = flags;
        } else if bytes.len() == 1 {
            // Migrate v1 4-bit toggle byte (master | eco | def | army).
            let old = bytes[0];
            let mut flags = 0u8;
            if old & (1 << 0) != 0 {
                flags |= FLAG_MASTER;
            }
            if old & ((1 << 1) | (1 << 2)) != 0 {
                flags |= FLAG_BASE;
            }
            if old & (1 << 2) != 0 {
                flags |= FLAG_COMBAT;
            }
            if old & (1 << 3) != 0 {
                flags |= FLAG_TRAIN | FLAG_COMBAT | FLAG_SUPERWEAPON;
            }
            self.flags = flags;
        }
    }

    fn classify_type(&mut self, ty: TypeRef) -> Option<TypeInfo> {
        if ty.0 == NO_HANDLE {
            return None;
        }
        let mut i = 0;
        while i < self.type_count {
            if self.types[i].raw == ty.0 {
                return Some(self.types[i]);
            }
            i += 1;
        }
        if self.type_count >= MAX_TYPES {
            return None;
        }
        let info = inspect_type(ty);
        self.types[self.type_count] = info;
        self.type_count += 1;
        Some(info)
    }

    fn is_bad_cell(&self, cell: i64, now: i32) -> bool {
        let mut i = 0;
        while i < MAX_BAD_CELLS {
            if self.bad_cells[i].handle == cell && self.bad_cells[i].until_frame > now {
                return true;
            }
            i += 1;
        }
        false
    }

    fn mark_bad_cell(&mut self, cell: i64, until_frame: i32) {
        if cell == NO_HANDLE {
            return;
        }
        upsert_timed(&mut self.bad_cells, cell, until_frame);
    }

    fn is_manually_held(&self, unit: i64, now: i32) -> bool {
        let mut i = 0;
        while i < MAX_MANUAL_HOLDS {
            if self.manual_holds[i].handle == unit && self.manual_holds[i].until_frame > now {
                return true;
            }
            i += 1;
        }
        false
    }

    fn hold_manual(&mut self, unit: i64, until_frame: i32) {
        if unit == NO_HANDLE {
            return;
        }
        upsert_timed(&mut self.manual_holds, unit, until_frame);
    }

    // The repair order toggles the wrench. Once either the
    // player or this co-pilot uses the wrench, leave it alone until full health.
    fn repair_slot(&self, building: i64) -> Option<usize> {
        self.repairs[..self.repair_count]
            .iter()
            .position(|repair| repair.building == building)
    }

    fn hold_repair(&mut self, building: i64, pending: bool) {
        if let Some(slot) = self.repair_slot(building) {
            self.repairs[slot].pending &= pending;
        } else if self.repair_count < MAX_REPAIR_TRACK {
            self.repairs[self.repair_count] = Repair { building, pending };
            self.repair_count += 1;
        }
    }

    fn release_repair(&mut self, building: i64) {
        if let Some(slot) = self.repair_slot(building) {
            self.repair_count -= 1;
            self.repairs[slot] = self.repairs[self.repair_count];
        }
    }
}

fn upsert_timed<const N: usize>(table: &mut [TimedHandle; N], handle: i64, until_frame: i32) {
    let mut slot = 0usize;
    let mut oldest = i32::MAX;
    let mut i = 0;
    while i < N {
        if table[i].handle == handle {
            table[i].until_frame = until_frame;
            return;
        }
        if table[i].handle == NO_HANDLE {
            slot = i;
            break;
        }
        if table[i].until_frame < oldest {
            oldest = table[i].until_frame;
            slot = i;
        }
        i += 1;
    }
    table[slot] = TimedHandle {
        handle,
        until_frame,
    };
}

static STATE: CellState<CopilotState> = CellState::new(CopilotState::new());

static BTN_MASTER: NodeSlot = NodeSlot::new();
static BTN_SETTINGS: NodeSlot = NodeSlot::new();
static PANEL_SETTINGS: NodeSlot = NodeSlot::new();
static BTN_BASE: NodeSlot = NodeSlot::new();
static BTN_TRAIN: NodeSlot = NodeSlot::new();
static BTN_COMBAT: NodeSlot = NodeSlot::new();
static BTN_SUPERWEAPON: NodeSlot = NodeSlot::new();

// ------------------------------------------------------------ Rules introspection

fn eq_ignore_ascii_case(a: &str, b: &str) -> bool {
    let ab = a.as_bytes();
    let bb = b.as_bytes();
    if ab.len() != bb.len() {
        return false;
    }
    let mut i = 0;
    while i < ab.len() {
        if ab[i].to_ascii_lowercase() != bb[i].to_ascii_lowercase() {
            return false;
        }
        i += 1;
    }
    true
}

fn rule_yes(section: &str, key: &str) -> bool {
    let mut buf = [0u8; 16];
    match client::rules_get(section, key, &mut buf) {
        Ok(val) => matches!(
            val.trim().as_bytes().first().copied(),
            Some(b'y' | b'Y' | b't' | b'T' | b'1')
        ),
        Err(_) => false,
    }
}

fn rule_nonempty(section: &str, key: &str) -> bool {
    let mut buf = [0u8; 48];
    match client::rules_get(section, key, &mut buf) {
        Ok(val) => {
            let t = val.trim();
            !t.is_empty() && !eq_ignore_ascii_case(t, "none")
        }
        Err(_) => false,
    }
}

fn rule_int(section: &str, key: &str, default: i32) -> i32 {
    let mut buf = [0u8; 24];
    let Ok(val) = client::rules_get(section, key, &mut buf) else {
        return default;
    };
    let bytes = val.trim().as_bytes();
    if bytes.is_empty() {
        return default;
    }
    let (neg, start) = if bytes[0] == b'-' {
        (true, 1)
    } else if bytes[0] == b'+' {
        (false, 1)
    } else {
        (false, 0)
    };
    let mut acc: i32 = 0;
    let mut any = false;
    let mut i = start;
    while i < bytes.len() {
        let b = bytes[i];
        if b.is_ascii_digit() {
            acc = acc.saturating_mul(10).saturating_add(i32::from(b - b'0'));
            any = true;
        } else {
            break;
        }
        i += 1;
    }
    if !any {
        return default;
    }
    if neg { -acc } else { acc }
}

fn inspect_type(ty: TypeRef) -> TypeInfo {
    let category = client::get(ty, Prop::Category).unwrap_or(-1) as i8;
    let cost = client::get(ty, Prop::Cost).unwrap_or(0) as i32;
    let power = client::get(ty, Prop::Power).unwrap_or(0) as i32;
    let strength = client::get(ty, Prop::Strength).unwrap_or(0) as i32;
    let mut roles: u16 = 0;
    let mut tech_level: i16 = 1;

    let mut name_buf = [0u8; 48];
    if let Ok(sec) = client::name_of(NameKind::TechnoType, ty.id(), &mut name_buf) {
        tech_level = rule_int(sec, "TechLevel", 1) as i16;
        let has_primary = rule_nonempty(sec, "Primary");

        let mut weapon_buf = [0u8; 48];
        if let Ok(weapon_name) = client::rules_get(sec, "Primary", &mut weapon_buf) {
            let wname = weapon_name.trim();
            if !wname.is_empty() && !eq_ignore_ascii_case(wname, "none") {
                let mut proj_buf = [0u8; 48];
                if let Ok(proj) = client::rules_get(wname, "Projectile", &mut proj_buf) {
                    if rule_yes(proj.trim(), "AA") {
                        roles |= ROLE_ANTI_AIR;
                    }
                }
            }
        }
        let mut sec_weapon_buf = [0u8; 48];
        if let Ok(weapon_name) = client::rules_get(sec, "Secondary", &mut sec_weapon_buf) {
            let wname = weapon_name.trim();
            if !wname.is_empty() && !eq_ignore_ascii_case(wname, "none") {
                let mut proj_buf = [0u8; 48];
                if let Ok(proj) = client::rules_get(wname, "Projectile", &mut proj_buf) {
                    if rule_yes(proj.trim(), "AA") {
                        roles |= ROLE_ANTI_AIR;
                    }
                }
            }
        }

        if category == Category::Building as i8 {
            if rule_yes(sec, "Wall") || rule_yes(sec, "Gate") {
                roles |= ROLE_WALL_OR_GATE;
            } else {
                let mut cat_buf = [0u8; 24];
                let build_cat = client::rules_get(sec, "BuildCat", &mut cat_buf)
                    .unwrap_or("")
                    .trim();
                if rule_yes(sec, "ConstructionYard") {
                    roles |= ROLE_CONYARD;
                }
                if power > 0 && !rule_yes(sec, "ConstructionYard") && !rule_yes(sec, "Refinery") {
                    roles |= ROLE_POWER;
                }
                if rule_yes(sec, "Refinery")
                    || rule_yes(sec, "ResourceDestination")
                    || (eq_ignore_ascii_case(build_cat, "Resource")
                        && rule_int(sec, "Storage", 0) > 0)
                {
                    roles |= ROLE_REFINERY;
                }
                let mut fac_buf = [0u8; 32];
                if let Ok(fac) = client::rules_get(sec, "Factory", &mut fac_buf) {
                    let f = fac.trim();
                    if eq_ignore_ascii_case(f, "InfantryType") {
                        roles |= ROLE_BARRACKS;
                    } else if eq_ignore_ascii_case(f, "UnitType") && !rule_yes(sec, "Naval") {
                        roles |= ROLE_WAR_FACTORY;
                    } else if eq_ignore_ascii_case(f, "AircraftType") {
                        roles |= ROLE_AIRPAD;
                    }
                }
                if rule_yes(sec, "Helipad") {
                    roles |= ROLE_AIRPAD;
                }
                if rule_yes(sec, "Radar") || rule_yes(sec, "SpySat") {
                    roles |= ROLE_RADAR;
                }
                if rule_nonempty(sec, "SuperWeapon") {
                    roles |= ROLE_SUPERWEAPON;
                }
                if (eq_ignore_ascii_case(build_cat, "Combat") || rule_yes(sec, "IsBaseDefense"))
                    && has_primary
                    && roles & (ROLE_CONYARD | ROLE_POWER | ROLE_REFINERY | ROLE_SUPERWEAPON) == 0
                {
                    roles |= ROLE_DEFENSE;
                }
                if roles == 0
                    && tech_level >= 6
                    && cost >= 1500
                    && eq_ignore_ascii_case(build_cat, "Tech")
                {
                    roles |= ROLE_TECH_LAB;
                }
            }
        } else if category == Category::Vehicle as i8 {
            let mut deploy_buf = [0u8; 48];
            let deploys_to_cy = client::rules_get(sec, "DeploysInto", &mut deploy_buf)
                .ok()
                .map(|s| s.trim())
                .filter(|s| !s.is_empty() && !eq_ignore_ascii_case(s, "none"))
                .is_some_and(|target| rule_yes(target, "ConstructionYard"));
            if deploys_to_cy {
                roles |= ROLE_MCV;
            } else if rule_yes(sec, "Harvester") || rule_yes(sec, "ResourceGatherer") {
                roles |= ROLE_HARVESTER;
            } else if rule_int(sec, "Storage", 0) > 0 && rule_nonempty(sec, "DeploysInto") {
                // Mobile refinery/harvester such as Yuri's Slave Miner.
                roles |= ROLE_HARVESTER | ROLE_REFINERY;
            } else if has_primary && cost > 0 && !rule_yes(sec, "Naval") {
                roles |= ROLE_COMBAT;
            }
        } else if category == Category::Infantry as i8 {
            if has_primary
                && cost > 0
                && !rule_yes(sec, "Engineer")
                && !rule_yes(sec, "Infiltrate")
                && !rule_yes(sec, "Agent")
            {
                roles |= ROLE_COMBAT;
            }
        } else if category == Category::Aircraft as i8 && has_primary && cost > 0 {
            roles |= ROLE_COMBAT;
        }
    }

    TypeInfo {
        raw: ty.0,
        category,
        roles,
        cost,
        power,
        strength,
        tech_level,
    }
}

// ------------------------------------------------------------ Order budget helper

struct OrderCap {
    left: u8,
}

impl OrderCap {
    const fn new(max: u8) -> Self {
        Self { left: max }
    }

    fn send(&mut self, order: &Order) -> bool {
        if self.left == 0 {
            return false;
        }
        if Client::order(order).is_ok() {
            self.left -= 1;
            true
        } else {
            false
        }
    }
}

// ------------------------------------------------------------ HUD overlay & Settings UI

// Above the command bar, clear of notifications and the sidebar.
const BOTTOM_LEFT: i64 = 6;
const BAR_X: i64 = 10;
const BAR_Y: i64 = 40;
const BUTTON_HEIGHT: i64 = 22;
const MASTER_WIDTH: i64 = 148;
const GAP: i64 = 3;
const PANEL_ROW_W: i32 = 156;
const PANEL_ROW_H: i32 = 20;

fn make_bar_button(x: i64, width: i64) -> Option<Node> {
    let node = Ui::create_with(
        NodeKind::Button,
        Node(NO_HANDLE),
        &[
            (Prop::Hold, BOTTOM_LEFT),
            (Prop::X, x),
            (Prop::Y, BAR_Y),
            (Prop::Width, width),
            (Prop::Height, BUTTON_HEIGHT),
            (Prop::Visible, 0),
        ],
    )
    .ok()?;
    let _ = node.set_clickable(true);
    Some(node)
}

fn make_panel_button(parent: Node) -> Option<Node> {
    let node = Ui::create_with(
        NodeKind::Button,
        parent,
        &[
            (Prop::Width, i64::from(PANEL_ROW_W)),
            (Prop::Height, i64::from(PANEL_ROW_H)),
        ],
    )
    .ok()?;
    let _ = node.set_clickable(true);
    Some(node)
}

fn start() {
    let st = STATE.get_mut();
    st.load_prefs();
    // Each match starts under manual control. Keep the individual task choices.
    st.flags &= !FLAG_MASTER;
    st.settings_open = false;
    st.last_hud_key = u32::MAX;

    // Reuse existing buttons after catch-up.
    if BTN_MASTER.get().is_none() {
        if let Some(btn) = make_bar_button(BAR_X, MASTER_WIDTH) {
            BTN_MASTER.set(btn);
        }
    }
    if BTN_SETTINGS.get().is_none() {
        if let Some(btn) = make_bar_button(BAR_X + MASTER_WIDTH + GAP, 68) {
            BTN_SETTINGS.set(btn);
        }
    }
    // Player overlays cannot request outside-click dismissal. The Settings button closes the panel.
    if PANEL_SETTINGS.get().is_none() {
        if let Ok(panel) = Ui::create_with(
            NodeKind::Column,
            Node(NO_HANDLE),
            &[
                (Prop::Hold, BOTTOM_LEFT),
                (Prop::X, BAR_X),
                (Prop::Y, BAR_Y + BUTTON_HEIGHT + GAP),
                (Prop::Gap, 0),
                (Prop::Visible, 0),
            ],
        ) {
            PANEL_SETTINGS.set(panel);
            for slot in [&BTN_BASE, &BTN_TRAIN, &BTN_COMBAT, &BTN_SUPERWEAPON] {
                if let Some(btn) = make_panel_button(panel) {
                    slot.set(btn);
                }
            }
        }
    }
}

fn update_hud(st: &mut CopilotState, show: bool) {
    if !show {
        st.settings_open = false;
        st.flags &= !FLAG_MASTER;
    }
    let open = show && st.settings_open;
    let key = (u32::from(show) << 9) | (u32::from(open) << 8) | u32::from(st.flags);
    if st.last_hud_key == key {
        return;
    }
    st.last_hud_key = key;

    let master = BTN_MASTER.get();
    if !master.is_none() {
        let _ = master.set_visible(show);
        if show {
            let label = if st.master_on() {
                "Auto Commander: ON"
            } else {
                "Auto Commander: OFF"
            };
            let _ = master.set_label(label);
            let _ = master.set_enabled(true);
        }
    }
    let settings_btn = BTN_SETTINGS.get();
    if !settings_btn.is_none() {
        let _ = settings_btn.set_visible(show);
        if show {
            let _ = settings_btn.set_label(if open { "Close" } else { "Settings" });
            let _ = settings_btn.set_enabled(true);
        }
    }
    let panel = PANEL_SETTINGS.get();
    if !panel.is_none() {
        let _ = panel.set_visible(open);
    }
    if !open {
        return;
    }

    let toggles: [(&NodeSlot, u8, &str, &str); 4] = [
        (&BTN_BASE, FLAG_BASE, "Build Base: ON", "Build Base: OFF"),
        (&BTN_TRAIN, FLAG_TRAIN, "Train Army: ON", "Train Army: OFF"),
        (
            &BTN_COMBAT,
            FLAG_COMBAT,
            "Fight & Attack: ON",
            "Fight & Attack: OFF",
        ),
        (
            &BTN_SUPERWEAPON,
            FLAG_SUPERWEAPON,
            "Superweapons: ON",
            "Superweapons: OFF",
        ),
    ];
    for (slot, bit, on_txt, off_txt) in toggles {
        let node = slot.get();
        if !node.is_none() {
            let _ = node.set_label(if st.has_flag(bit) { on_txt } else { off_txt });
            let _ = node.set_enabled(true);
        }
    }
}

// ------------------------------------------------------------ Events

fn toggle_task(st: &mut CopilotState, bit: u8) {
    st.flags ^= bit;
    if !st.has_flag(TASK_FLAGS) {
        st.flags &= !FLAG_MASTER;
    }
    // Send every change immediately so even a match ending now can save it.
    let data = [PREFS_VERSION, st.flags & !FLAG_MASTER, 1];
    st.prefs_dirty = Storage::write(PREFS_KEY, &data).is_ok();
}

fn on_click(event: &ClientEventRecord) {
    let st = STATE.get_mut();
    let node = event.node();
    if node.is_none() {
        return;
    }
    if node == BTN_MASTER.get() {
        if st.has_flag(TASK_FLAGS) {
            st.flags ^= FLAG_MASTER;
        } else {
            // Let the player choose a task before starting.
            st.settings_open = true;
        }
    } else if node == BTN_SETTINGS.get() {
        st.settings_open = !st.settings_open;
    } else if node == BTN_BASE.get() {
        toggle_task(st, FLAG_BASE);
    } else if node == BTN_TRAIN.get() {
        toggle_task(st, FLAG_TRAIN);
    } else if node == BTN_COMBAT.get() {
        toggle_task(st, FLAG_COMBAT);
    } else if node == BTN_SUPERWEAPON.get() {
        toggle_task(st, FLAG_SUPERWEAPON);
    }
}

fn on_sim_event(event: &ClientEventRecord) {
    let Some(sim) = event.sim_event() else {
        return;
    };
    let me = Client::viewer();
    if me.is_none() || sim.house != me.0 {
        return;
    }
    let st = STATE.get_mut();
    let now = client::frame();

    // Respect human commands: leave any manually ordered unit alone for 30 seconds.
    if sim.kind == Event::COMMANDED && sim.subject != NO_HANDLE {
        if sim.value == Command::ToggleRepair as i64 {
            st.hold_repair(sim.subject, false);
        }
        if CommandIssuer::from_id(sim.id) == Some(CommandIssuer::Player) {
            st.hold_manual(sim.subject, now.saturating_add(MANUAL_HOLD_FRAMES));
        }
        return;
    }

    if sim.kind == Event::KILLED {
        st.release_repair(sim.subject);
    }

    if sim.kind == Event::ORDER_REFUSED {
        // An accepted order can still be dropped from a full command queue.
        // Only undo a pending request. A player's wrench choice takes priority.
        if sim.value == Command::ToggleRepair as i64
            && st
                .repair_slot(sim.subject)
                .is_some_and(|slot| st.repairs[slot].pending)
        {
            st.release_repair(sim.subject);
            st.repair_candidate = NO_HANDLE;
        }
        if sim.value2 == RefuseReason::RATE_LIMITED {
            st.backoff_until = now.saturating_add(30);
        } else if sim.value == Command::PlaceReadyBuilding as i64
            && sim.value2 == RefuseReason::CANNOT_PLACE
        {
            let cell = if sim.cell != NO_HANDLE {
                sim.cell
            } else {
                st.last_place_cell
            };
            st.mark_bad_cell(cell, now.saturating_add(240));
        }
    }
}

// ------------------------------------------------------------ Decision cycle

#[derive(Clone, Copy, Default)]
struct BaseCounts {
    yards: u16,
    powers: u16,
    refineries: u16,
    barracks: u16,
    war_factories: u16,
    radars: u16,
    tech_labs: u16,
    airpads: u16,
    defenses: u16,
    superweapons: u16,
    harvesters: u16,
    infantry: u16,
    vehicles: u16,
    aircraft: u16,
}

fn unit_is_free_for_copilot(st: &CopilotState, unit: Techno, now: i32) -> bool {
    if st.is_manually_held(unit.0, now) {
        return false;
    }
    // A selection reserves the unit even before the player gives an order.
    // If the host cannot confirm both facts, leave control with the player.
    client::get(unit, Prop::Selected) == Ok(0) && client::get(unit, Prop::ControlGroup) == Ok(-1)
}

fn render(dt: f32, _alpha: f32) {
    let me = Client::viewer();
    let allowed = !me.is_none()
        && !Client::is_spectator()
        && client::get(Global, Prop::AutomationAllowed) == Ok(1)
        && client::get(me, Prop::IsDefeated) == Ok(0);

    let st = STATE.get_mut();
    st.finish_prefs(dt);
    update_hud(st, allowed);

    if !allowed || !st.master_on() {
        return;
    }
    let now = client::frame();
    if now < st.backoff_until || now.saturating_sub(st.last_sim_frame) < DECISION_INTERVAL {
        return;
    }
    if client::budget_left() < BUDGET_GUARD {
        return;
    }
    st.last_sim_frame = now;

    let mut orders = OrderCap::new(MAX_ORDERS_PER_CYCLE);

    // 1. Scan our own live on-map objects.
    let mut counts = BaseCounts::default();
    let mut mcv = Techno(NO_HANDLE);
    let mut yard_cell = Cell(NO_HANDLE);
    let mut damaged_building = Techno(NO_HANDLE);
    let mut idle_harv = Techno(NO_HANDLE);
    let mut free_combat = [Techno(NO_HANDLE); 32];
    let mut free_combat_len = 0usize;

    let mut obj_find = Find::objects()
        .owned_by(me)
        .where_prop(Prop::OnMap, Op::Eq, 1);
    let mut page = [NO_HANDLE; 32];
    let mut after = 0;
    for _ in 0..8 {
        if client::budget_left() < BUDGET_SCAN_GUARD {
            break;
        }
        let Ok((count, next)) = client::find_page(&mut obj_find, &mut page, after) else {
            break;
        };
        for &raw in &page[..count] {
            if client::budget_left() < BUDGET_SCAN_GUARD {
                break;
            }
            let unit = Techno(raw);
            let Ok(ty_raw) = client::get(unit, Prop::Type) else {
                continue;
            };
            let Some(info) = st.classify_type(TypeRef(ty_raw)) else {
                continue;
            };
            if info.category == Category::Building as i8 {
                if info.has(ROLE_CONYARD) {
                    counts.yards += 1;
                    if yard_cell.0 == NO_HANDLE {
                        if let Ok(c) = client::get(unit, Prop::Cell) {
                            yard_cell = Cell(c);
                        }
                    }
                }
                if info.has(ROLE_POWER) {
                    counts.powers += 1;
                }
                if info.has(ROLE_REFINERY) {
                    counts.refineries += 1;
                }
                if info.has(ROLE_BARRACKS) {
                    counts.barracks += 1;
                }
                if info.has(ROLE_WAR_FACTORY) {
                    counts.war_factories += 1;
                }
                if info.has(ROLE_RADAR) {
                    counts.radars += 1;
                }
                if info.has(ROLE_TECH_LAB) {
                    counts.tech_labs += 1;
                }
                if info.has(ROLE_AIRPAD) {
                    counts.airpads += 1;
                }
                if info.has(ROLE_DEFENSE) {
                    counts.defenses += 1;
                }
                if info.has(ROLE_SUPERWEAPON) {
                    counts.superweapons += 1;
                }
                if (st.base_on() || st.repair_count > 0) && !info.has(ROLE_WALL_OR_GATE) {
                    let hp = client::get(unit, Prop::Health).unwrap_or(0);
                    let max_hp = i64::from(info.strength);
                    if max_hp > 0 && hp >= max_hp {
                        st.release_repair(raw);
                    } else if st.base_on()
                        && hp > 0
                        && hp * 100 < max_hp * 65
                        && damaged_building.0 == NO_HANDLE
                        && st.repair_count < MAX_REPAIR_TRACK
                        && st.repair_slot(raw).is_none()
                        && unit_is_free_for_copilot(st, unit, now)
                    {
                        damaged_building = unit;
                    }
                }
            } else if info.category == Category::Vehicle as i8 {
                if info.has(ROLE_MCV) && mcv.0 == NO_HANDLE {
                    mcv = unit;
                } else if info.has(ROLE_HARVESTER) {
                    counts.harvesters += 1;
                    if info.has(ROLE_REFINERY) {
                        counts.refineries += 1;
                    }
                    if st.base_on()
                        && st.harvest_orders.prefer(raw, idle_harv.0, now)
                        && unit_is_free_for_copilot(st, unit, now)
                        && is_idle(unit)
                    {
                        idle_harv = unit;
                    }
                } else if info.has(ROLE_COMBAT) {
                    counts.vehicles += 1;
                    if free_combat_len < free_combat.len()
                        && unit_is_free_for_copilot(st, unit, now)
                    {
                        free_combat[free_combat_len] = unit;
                        free_combat_len += 1;
                    }
                }
            } else if info.category == Category::Infantry as i8 {
                if info.has(ROLE_COMBAT) {
                    counts.infantry += 1;
                    if free_combat_len < free_combat.len()
                        && unit_is_free_for_copilot(st, unit, now)
                    {
                        free_combat[free_combat_len] = unit;
                        free_combat_len += 1;
                    }
                }
            } else if info.category == Category::Aircraft as i8 && info.has(ROLE_COMBAT) {
                counts.aircraft += 1;
                if free_combat_len < free_combat.len() && unit_is_free_for_copilot(st, unit, now) {
                    free_combat[free_combat_len] = unit;
                    free_combat_len += 1;
                }
            }
        }
        if next == 0 {
            break;
        }
        after = next;
    }

    if yard_cell.0 != NO_HANDLE {
        st.base_cell = yard_cell.0;
    }
    let base = Cell(st.base_cell);
    let money = client::get(me, Prop::Money).unwrap_or(0);
    let power_out = client::get(me, Prop::PowerOutput).unwrap_or(0);
    let power_drain = client::get(me, Prop::PowerDrain).unwrap_or(0);
    let low_power = client::get(me, Prop::LowPower).unwrap_or(0) != 0;
    let power_margin = power_out - power_drain;

    // 2. Base & Economy: MCV deploy, damaged building repair, idle harvester, ready building placement.
    if st.base_on()
        && counts.yards == 0
        && mcv.0 != NO_HANDLE
        && now.saturating_sub(st.last_deploy_frame) >= 45
        && unit_is_free_for_copilot(st, mcv, now)
    {
        if orders.send(&Order::deploy_mcv(&[mcv])) {
            st.last_deploy_frame = now;
        }
    }

    // Give the game's own Auto Repair or a player click one decision cycle to arrive first.
    if damaged_building.0 != NO_HANDLE
        && st.repair_candidate == damaged_building.0
        && money >= 400
        && orders.send(&Order::toggle_repair(&[damaged_building]))
    {
        st.hold_repair(damaged_building.0, true);
    }
    st.repair_candidate = damaged_building.0;

    if idle_harv.0 != NO_HANDLE && counts.refineries > 0 && orders.left > 0 {
        let avoid = st.harvest_orders.begin_search(idle_harv.0, now);
        let ore = client::get(idle_harv, Prop::Cell)
            .ok()
            .filter(|&cell| cell != NO_HANDLE)
            .and_then(|cell| find_nearest_ore(me, Cell(cell), avoid));
        if let Some(cell) = ore {
            if orders.send(&Order::harvest(&[idle_harv], cell)) {
                st.harvest_orders.sent(idle_harv.0, cell.0, now);
            }
        }
    }

    if st.base_on() && base.0 != NO_HANDLE && client::budget_left() >= BUDGET_GUARD {
        place_ready_buildings(st, me, base, now, &mut orders);
    }

    // 3. Discover currently buildable types once if production is enabled and we have capacity.
    if (st.base_on() || st.train_on()) && orders.left > 0 && client::budget_left() >= BUDGET_GUARD {
        let mut buildable = [TypeInfo::EMPTY; 48];
        let mut b_len = 0usize;
        let mut tfind = Find::types(TypeRef::any(NameKind::TechnoType))
            .seen_by(me)
            .where_prop(Prop::Buildable, Op::Eq, 1);
        let mut tpage = [NO_HANDLE; 32];
        let mut tafter = 0;
        for _ in 0..4 {
            if client::budget_left() < BUDGET_SCAN_GUARD {
                break;
            }
            let Ok((count, next)) = client::find_page(&mut tfind, &mut tpage, tafter) else {
                break;
            };
            for &raw in &tpage[..count] {
                if b_len >= buildable.len() || client::budget_left() < BUDGET_SCAN_GUARD {
                    break;
                }
                if let Some(info) = st.classify_type(TypeRef(raw)) {
                    if !info.has(ROLE_WALL_OR_GATE) {
                        buildable[b_len] = info;
                        b_len += 1;
                    }
                }
            }
            if next == 0 {
                break;
            }
            tafter = next;
        }
        let bslice = &buildable[..b_len];

        if st.base_on() && counts.yards > 0 {
            queue_eco_structures(
                me,
                bslice,
                counts,
                money,
                low_power,
                power_margin,
                st.superweapon_on(),
                &mut orders,
            );
        }
        if st.base_on() && counts.yards > 0 {
            queue_defenses(me, bslice, counts, money, power_margin, &mut orders);
        }
        if st.train_on() || st.base_on() {
            queue_units(st, me, bslice, counts, money, &mut orders);
        }
    }

    // 4. Tactical defense scramble and coordinated attack waves (strictly ungrouped,
    //    non-player-controlled units).
    if orders.left > 0
        && free_combat_len > 0
        && client::budget_left() >= BUDGET_GUARD
        && st.combat_on()
    {
        run_combat(
            st,
            me,
            base,
            now,
            &free_combat[..free_combat_len],
            &mut orders,
        );
    }

    // 5. Superweapons when enabled and a visible enemy target exists.
    if st.superweapon_on()
        && counts.superweapons > 0
        && orders.left > 0
        && client::budget_left() >= BUDGET_GUARD
    {
        fire_ready_superweapons(st, me, now, &mut orders);
    }
}

fn is_idle(unit: Techno) -> bool {
    let m = client::get(unit, Prop::Mission).unwrap_or(Mission::Sleep as i64);
    m == Mission::Sleep as i64
        || m == Mission::Guard as i64
        || m == Mission::AreaGuard as i64
        || m == Mission::Stop as i64
}

fn place_ready_buildings(
    st: &mut CopilotState,
    me: House,
    base: Cell,
    now: i32,
    orders: &mut OrderCap,
) {
    let queues = [
        (Prop::Factory_Building_Ready, Prop::Factory_Building_Type),
        (Prop::Factory_Defense_Ready, Prop::Factory_Defense_Type),
    ];
    for (ready_prop, type_prop) in queues {
        if orders.left == 0 {
            continue;
        }
        if client::get(me, ready_prop).unwrap_or(0) == 0 {
            continue;
        }
        let Ok(ty_raw) = client::get(me, type_prop) else {
            continue;
        };
        if ty_raw == NO_HANDLE {
            continue;
        }
        let ty = TypeRef(ty_raw);
        if let Some(cell) = find_build_cell(st, me, ty, base, now) {
            st.last_place_cell = cell.0;
            orders.send(&Order::place_ready_building(ty, cell));
        }
    }
}

fn find_build_cell(
    st: &CopilotState,
    me: House,
    ty: TypeRef,
    base: Cell,
    now: i32,
) -> Option<Cell> {
    let mut find = Find::cells()
        .near(base, 14 * 256)
        .of_type(ty)
        .seen_by(me)
        .where_prop(Prop::Placeable, Op::Eq, 1);
    let mut page = [NO_HANDLE; 32];
    let mut after = 0;
    let mut best = NO_HANDLE;
    let mut best_score = i64::MAX;
    for _ in 0..3 {
        if client::budget_left() < BUDGET_SCAN_GUARD {
            break;
        }
        let Ok((count, next)) = client::find_page(&mut find, &mut page, after) else {
            break;
        };
        for &raw in &page[..count] {
            if st.is_bad_cell(raw, now) {
                continue;
            }
            let c = Cell(raw);
            let dx = i64::from(c.x()) - i64::from(base.x());
            let dy = i64::from(c.y()) - i64::from(base.y());
            let dist2 = dx * dx + dy * dy;
            let score = (dist2 - 36).abs();
            if score < best_score {
                best_score = score;
                best = raw;
            }
        }
        if next == 0 {
            break;
        }
        after = next;
    }
    if best == NO_HANDLE {
        None
    } else {
        Some(Cell(best))
    }
}

fn pick_cheapest(buildable: &[TypeInfo], role: u16, category: i8) -> Option<TypeInfo> {
    let mut best: Option<TypeInfo> = None;
    for &info in buildable {
        if info.category == category && info.has(role) {
            if best.is_none_or(|b| info.cost < b.cost) {
                best = Some(info);
            }
        }
    }
    best
}

fn pick_best_power(buildable: &[TypeInfo], money: i64) -> Option<TypeInfo> {
    let mut best: Option<TypeInfo> = None;
    for &info in buildable {
        if info.category == Category::Building as i8 && info.has(ROLE_POWER) {
            let affordable = i64::from(info.cost) <= money + 200;
            let take = match best {
                None => true,
                Some(b) => {
                    let b_aff = i64::from(b.cost) <= money + 200;
                    if affordable && !b_aff {
                        true
                    } else if affordable == b_aff {
                        info.power > b.power
                    } else {
                        false
                    }
                }
            };
            if take {
                best = Some(info);
            }
        }
    }
    best
}

fn queue_eco_structures(
    me: House,
    buildable: &[TypeInfo],
    c: BaseCounts,
    money: i64,
    low_power: bool,
    power_margin: i64,
    build_superweapons: bool,
    orders: &mut OrderCap,
) {
    let busy = client::get(me, Prop::Factory_Building_Queued).unwrap_or(0) != 0
        || client::get(me, Prop::Factory_Building_Ready).unwrap_or(0) != 0;
    if busy || orders.left == 0 {
        return;
    }
    let want: Option<TypeInfo> = if low_power || c.powers == 0 || power_margin < 50 {
        pick_best_power(buildable, money)
    } else if c.refineries == 0 {
        pick_cheapest(buildable, ROLE_REFINERY, Category::Building as i8)
    } else if c.barracks == 0 {
        pick_cheapest(buildable, ROLE_BARRACKS, Category::Building as i8)
    } else if c.war_factories == 0 {
        pick_cheapest(buildable, ROLE_WAR_FACTORY, Category::Building as i8)
    } else if c.refineries < 2 && money >= 1800 {
        pick_cheapest(buildable, ROLE_REFINERY, Category::Building as i8)
    } else if c.radars == 0 && power_margin >= 60 && money >= 1000 {
        pick_cheapest(buildable, ROLE_RADAR, Category::Building as i8)
    } else if c.tech_labs == 0 && power_margin >= 80 && money >= 1800 {
        pick_cheapest(buildable, ROLE_TECH_LAB, Category::Building as i8)
    } else if c.airpads == 0 && power_margin >= 60 && money >= 1200 {
        pick_cheapest(buildable, ROLE_AIRPAD, Category::Building as i8)
    } else if build_superweapons && c.superweapons == 0 && power_margin >= 150 && money >= 3500 {
        pick_cheapest(buildable, ROLE_SUPERWEAPON, Category::Building as i8)
    } else if power_margin < 100 && c.powers < 6 && money >= 800 {
        pick_best_power(buildable, money)
    } else {
        None
    };
    if let Some(info) = want {
        orders.send(&Order::queue_production(TypeRef(info.raw)));
    }
}

fn queue_defenses(
    me: House,
    buildable: &[TypeInfo],
    c: BaseCounts,
    money: i64,
    power_margin: i64,
    orders: &mut OrderCap,
) {
    let busy = client::get(me, Prop::Factory_Defense_Queued).unwrap_or(0) != 0
        || client::get(me, Prop::Factory_Defense_Ready).unwrap_or(0) != 0;
    if busy || orders.left == 0 || c.war_factories == 0 || c.defenses >= 4 {
        return;
    }
    if money < 1100 || power_margin < 60 {
        return;
    }
    let want_aa = c.defenses % 2 == 1;
    let mut pick: Option<TypeInfo> = None;
    for &info in buildable {
        if info.category == Category::Building as i8 && info.has(ROLE_DEFENSE) {
            if want_aa && info.has(ROLE_ANTI_AIR) {
                pick = Some(info);
                break;
            }
            if pick.is_none_or(|b| info.cost < b.cost) {
                pick = Some(info);
            }
        }
    }
    if let Some(info) = pick {
        orders.send(&Order::queue_production(TypeRef(info.raw)));
    }
}

fn queue_units(
    st: &mut CopilotState,
    me: House,
    buildable: &[TypeInfo],
    c: BaseCounts,
    money: i64,
    orders: &mut OrderCap,
) {
    if st.train_on() && client::get(me, Prop::Factory_Infantry_Ready).unwrap_or(0) != 0 {
        orders.send(&Order::take_product(KIND_INFANTRY));
    }
    if (st.train_on() || st.base_on())
        && client::get(me, Prop::Factory_Vehicle_Ready).unwrap_or(0) != 0
    {
        orders.send(&Order::take_product(KIND_VEHICLE));
    }
    if st.train_on() && client::get(me, Prop::Factory_Aircraft_Ready).unwrap_or(0) != 0 {
        orders.send(&Order::take_product(KIND_AIRCRAFT));
    }

    let cyc = st.train_cycle;
    st.train_cycle = cyc.wrapping_add(1);

    // Vehicle factory: harvesters + armor.
    if orders.left > 0
        && c.war_factories > 0
        && client::get(me, Prop::Factory_Vehicle_Queued).unwrap_or(0) == 0
    {
        let harv_target = (c.refineries * 2).clamp(1, 4);
        if st.base_on() && c.harvesters < harv_target && money >= 1000 {
            if let Some(harv) = pick_cheapest(buildable, ROLE_HARVESTER, Category::Vehicle as i8) {
                orders.send(&Order::queue_production(TypeRef(harv.raw)));
            }
        } else if st.train_on() && c.vehicles < 18 && money >= 700 {
            if let Some(veh) = pick_combat_unit(buildable, Category::Vehicle as i8, money, cyc) {
                orders.send(&Order::queue_production(TypeRef(veh.raw)));
            }
        }
    }

    // Infantry factory.
    if orders.left > 0
        && st.train_on()
        && c.barracks > 0
        && c.infantry < 14
        && money >= 450
        && client::get(me, Prop::Factory_Infantry_Queued).unwrap_or(0) == 0
    {
        if let Some(inf) = pick_combat_unit(buildable, Category::Infantry as i8, money, cyc) {
            orders.send(&Order::queue_production(TypeRef(inf.raw)));
        }
    }

    // Aircraft factory.
    if orders.left > 0
        && st.train_on()
        && c.airpads > 0
        && c.aircraft < 4
        && money >= 1200
        && client::get(me, Prop::Factory_Aircraft_Queued).unwrap_or(0) == 0
    {
        if let Some(air) = pick_combat_unit(buildable, Category::Aircraft as i8, money, cyc) {
            orders.send(&Order::queue_production(TypeRef(air.raw)));
        }
    }
}

fn pick_combat_unit(
    buildable: &[TypeInfo],
    category: i8,
    money: i64,
    cycle: u32,
) -> Option<TypeInfo> {
    let mut candidates = [TypeInfo::EMPTY; 16];
    let mut count = 0usize;
    for &info in buildable {
        if info.category == category
            && info.has(ROLE_COMBAT)
            && i64::from(info.cost) <= money + 250
            && count < candidates.len()
        {
            candidates[count] = info;
            count += 1;
        }
    }
    if count == 0 {
        return None;
    }
    if money >= 1800 && cycle % 3 != 0 {
        let mut strongest = candidates[0];
        let mut best_score = i32::from(strongest.tech_level) * 200 + strongest.cost;
        let mut i = 1;
        while i < count {
            let score = i32::from(candidates[i].tech_level) * 200 + candidates[i].cost;
            if score > best_score {
                strongest = candidates[i];
                best_score = score;
            }
            i += 1;
        }
        return Some(strongest);
    }
    Some(candidates[(cycle as usize) % count])
}

fn offensive_strike(sw_ty: TypeRef) -> Option<(Category, i32)> {
    let mut name_buf = [0u8; 48];
    let Ok(sec) = client::name_of(NameKind::SuperWeapon, sw_ty.id(), &mut name_buf) else {
        return None;
    };
    let mut kind_buf = [0u8; 32];
    let Ok(kind) = client::rules_get(sec, "Type", &mut kind_buf) else {
        return None;
    };
    let t = kind.trim();
    if eq_ignore_ascii_case(t, "LightningStorm") {
        // A fast recharge can finish during the countdown or the storm itself.
        if client::get(Global, Prop::IonStormActive) == Ok(1) {
            return None;
        }
        let warning = rule_int("General", "LightningDeferment", 250).max(0);
        let duration = rule_int("General", "LightningStormDuration", 180).max(0);
        let delay = warning
            .saturating_add(duration)
            .saturating_add(DECISION_INTERVAL);
        return Some((Category::Building, delay));
    }
    if eq_ignore_ascii_case(t, "GeneticConverter") || eq_ignore_ascii_case(t, "GeneticMutator") {
        return Some((Category::Infantry, 0));
    }
    (eq_ignore_ascii_case(t, "MultiMissile") || eq_ignore_ascii_case(t, "PsychicDominator"))
        .then_some((Category::Building, 0))
}

fn find_nearest_ore(me: House, origin: Cell, avoid: Option<i64>) -> Option<Cell> {
    let mut find =
        Find::cells()
            .near(origin, 24 * 256)
            .seen_by(me)
            .where_prop(Prop::Ore, Op::Gt, 0);
    let mut page = [NO_HANDLE; 32];
    let mut after = 0;
    let mut best = NO_HANDLE;
    let mut best_d2 = i64::MAX;
    for _ in 0..4 {
        if client::budget_left() < BUDGET_SCAN_GUARD {
            break;
        }
        let Ok((count, next)) = client::find_page(&mut find, &mut page, after) else {
            break;
        };
        for &raw in &page[..count] {
            if Some(raw) == avoid {
                continue;
            }
            let c = Cell(raw);
            let dx = i64::from(c.x()) - i64::from(origin.x());
            let dy = i64::from(c.y()) - i64::from(origin.y());
            let d2 = dx * dx + dy * dy;
            if d2 < best_d2 {
                best_d2 = d2;
                best = raw;
            }
        }
        if next == 0 {
            break;
        }
        after = next;
    }
    if best == NO_HANDLE {
        None
    } else {
        Some(Cell(best))
    }
}

fn find_visible_enemy(
    me: House,
    near: Option<(Cell, i32)>,
    category: Option<Category>,
) -> Option<(Techno, Cell)> {
    let mut find = Find::objects()
        .seen_by(me)
        .where_prop(Prop::OnMap, Op::Eq, 1)
        .where_prop(Prop::Owner, Op::Ne, me.0)
        .where_prop(Prop::HealthPercent, Op::Gt, 0);
    if let Some(category) = category {
        find = find.where_prop(Prop::Category, Op::Eq, category as i64);
    }
    if let Some((center, radius)) = near {
        find = find.near(center, radius);
    }
    let mut page = [NO_HANDLE; 32];
    let mut after = 0;
    for _ in 0..4 {
        if client::budget_left() < BUDGET_SCAN_GUARD {
            break;
        }
        let Ok((count, next)) = client::find_page(&mut find, &mut page, after) else {
            break;
        };
        for &raw in &page[..count] {
            let obj = Techno(raw);
            // Client queries already return only objects in sight. On 0.5.4
            // Relation is available on the displayed owner.
            let Ok(owner) = client::get(obj, Prop::Owner) else {
                continue;
            };
            if owner == NO_HANDLE
                || client::get(House(owner), Prop::Relation) != Ok(Relation::Enemy as i64)
            {
                continue;
            }
            let Ok(c) = client::get(obj, Prop::Cell) else {
                continue;
            };
            if c != NO_HANDLE {
                return Some((obj, Cell(c)));
            }
        }
        if next == 0 {
            break;
        }
        after = next;
    }
    None
}

fn run_combat(
    st: &mut CopilotState,
    me: House,
    base: Cell,
    now: i32,
    units: &[Techno],
    orders: &mut OrderCap,
) {
    // Collect idle, ungrouped, non-player-held combat units once.
    let mut idle = [Techno(NO_HANDLE); 24];
    let mut idle_len = 0usize;
    for &u in units {
        if idle_len >= idle.len() {
            break;
        }
        if is_idle(u) {
            idle[idle_len] = u;
            idle_len += 1;
        }
    }

    // Defense scramble with idle defenders if a visible enemy approaches our base.
    if base.0 != NO_HANDLE && idle_len > 0 {
        if let Some((threat, _)) = find_visible_enemy(me, Some((base, 16 * 256)), None) {
            let take = idle_len.min(12);
            orders.send(&Order::attack(&idle[..take], threat));
            return;
        }
    }

    // Coordinated attack waves with idle ungrouped combat units.
    if idle_len < ATTACK_WAVE_SIZE || now.saturating_sub(st.last_attack_frame) < 225 {
        return;
    }
    let target = find_visible_enemy(me, None, Some(Category::Building))
        .or_else(|| find_visible_enemy(me, None, None));
    if let Some((_, target_cell)) = target {
        if orders.send(&Order::attack_move(&idle[..idle_len], target_cell)) {
            st.last_attack_frame = now;
        }
    }
}

fn fire_ready_superweapons(st: &mut CopilotState, me: House, now: i32, orders: &mut OrderCap) {
    let mut find = Find::super_weapons()
        .owned_by(me)
        .where_prop(Prop::Ready, Op::Eq, 1);
    let mut page = [NO_HANDLE; 8];
    let Ok((count, _)) = client::find_page(&mut find, &mut page, 0) else {
        return;
    };
    for &raw in &page[..count] {
        if orders.left == 0 {
            break;
        }
        if let Ok(ty_raw) = client::get(Techno(raw), Prop::Type) {
            let ty = TypeRef(ty_raw);
            if ty_raw == NO_HANDLE {
                continue;
            }
            let Some((category, delay)) = offensive_strike(ty) else {
                continue;
            };
            if delay > 0 && now < st.next_storm_frame {
                continue;
            }
            let Some((_, target_cell)) = find_visible_enemy(me, None, Some(category)) else {
                continue;
            };
            if orders.send(&Order::launch_super_weapon(ty, target_cell)) && delay > 0 {
                st.next_storm_frame = now.saturating_add(delay);
            }
        }
    }
}

vera20k_sdk::on_start!(start);
vera20k_sdk::on_render!(render);
vera20k_sdk::on_client_event!(
    ClientEvent::Click => on_click,
    ClientEvent::SimEvent => on_sim_event,
);
