//! AutoPlay Bot (`Bots/autoplay_bot.wasm`): clean-room, faction-agnostic
//! WebAssembly bot module for VERA20k (`vera:sim@1.0`, RFC 0001 6j).
//!
//! Inspired by community AutoPlay work (`@HaoJun0823`). Uses dynamic rules
//! introspection (`Rules::get` + `Find::types` with `Buildable=1`),
//! `budget_left()` throttling (RFC 0.6.3), `OrderRefused` placement recovery,
//! and engine-side micro routines (`AttachRoutine`, RFC 0.6.5).
#![no_std]

use core::cell::UnsafeCell;

use vera20k_sdk::prelude::*;
use vera20k_sdk::{NO_HANDLE, get, name_of};

/// Dispatch key for `OrderRefused` trigger records.
const ON_ORDER_REFUSED: i32 = 1;

/// Budget safety margin kept before starting each phase.
const BUDGET_GUARD: i32 = 70_000;
const BUDGET_MICRO_GUARD: i32 = 50_000;

/// Factory kind indices for `Order::take_product`.
const KIND_INFANTRY: i64 = 2;
const KIND_VEHICLE: i64 = 3;
const KIND_AIRCRAFT: i64 = 5;

const MAX_TYPES: usize = 192;
const MAX_BAD_CELLS: usize = 24;
const MAX_ROUTINES: usize = 64;
const MAX_REPAIR_TRACK: usize = 32;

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
const ROLE_SPY_OR_ENG: u16 = 1 << 12;
const ROLE_COMBAT: u16 = 1 << 13;
const ROLE_ANTI_AIR: u16 = 1 << 14;
const ROLE_WALL_OR_GATE: u16 = 1 << 15;

#[derive(Clone, Copy)]
struct TypeInfo {
    raw: i64,
    category: i8,
    roles: u16,
    cost: i32,
    power: i32,
    strength: i32,
    range: i32,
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
        range: 0,
        tech_level: 0,
    };

    const fn has(&self, role: u16) -> bool {
        self.roles & role != 0
    }
}

#[derive(Clone, Copy)]
struct BadCell {
    cell: i64,
    until_frame: i32,
}

impl BadCell {
    const EMPTY: Self = Self {
        cell: NO_HANDLE,
        until_frame: 0,
    };
}

#[derive(Clone, Copy)]
struct TrackedUnit {
    handle: i64,
    kind: u8,
    until_frame: i32,
}

impl TrackedUnit {
    const EMPTY: Self = Self {
        handle: NO_HANDLE,
        kind: 0,
        until_frame: 0,
    };
}

#[derive(Clone, Copy)]
struct TrackedRepair {
    handle: i64,
    last_hp: i32,
    toggled_frame: i32,
}

impl TrackedRepair {
    const EMPTY: Self = Self {
        handle: NO_HANDLE,
        last_hp: 0,
        toggled_frame: 0,
    };
}

struct BotState {
    initialized: bool,
    house: i64,
    base_cell: i64,
    last_deploy_frame: i32,
    deploy_tries: i32,
    last_attack_frame: i32,
    last_scout_frame: i32,
    scout_phase: u32,
    last_status_frame: i32,
    last_place_cell: i64,
    train_cycle: u32,
    type_count: usize,
    types: [TypeInfo; MAX_TYPES],
    bad_cells: [BadCell; MAX_BAD_CELLS],
    routines: [TrackedUnit; MAX_ROUTINES],
    repairs: [TrackedRepair; MAX_REPAIR_TRACK],
    routines_attached: u32,
}

impl BotState {
    const fn new() -> Self {
        Self {
            initialized: false,
            house: NO_HANDLE,
            base_cell: NO_HANDLE,
            last_deploy_frame: 0,
            deploy_tries: 0,
            last_attack_frame: 0,
            last_scout_frame: 0,
            scout_phase: 0,
            last_status_frame: 0,
            last_place_cell: NO_HANDLE,
            train_cycle: 0,
            type_count: 0,
            types: [TypeInfo::EMPTY; MAX_TYPES],
            bad_cells: [BadCell::EMPTY; MAX_BAD_CELLS],
            routines: [TrackedUnit::EMPTY; MAX_ROUTINES],
            repairs: [TrackedRepair::EMPTY; MAX_REPAIR_TRACK],
            routines_attached: 0,
        }
    }

    fn find_type(&self, raw: i64) -> Option<TypeInfo> {
        let mut i = 0;
        while i < self.type_count {
            if self.types[i].raw == raw {
                return Some(self.types[i]);
            }
            i += 1;
        }
        None
    }

    fn classify_type(&mut self, ty: TypeRef) -> Option<TypeInfo> {
        if ty.is_none() {
            return None;
        }
        if let Some(existing) = self.find_type(ty.0) {
            return Some(existing);
        }
        if self.type_count >= MAX_TYPES || budget_left() < BUDGET_MICRO_GUARD {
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
            if self.bad_cells[i].cell == cell && self.bad_cells[i].until_frame > now {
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
        let mut free = 0usize;
        let mut oldest = i32::MAX;
        let mut i = 0;
        while i < MAX_BAD_CELLS {
            if self.bad_cells[i].cell == cell {
                self.bad_cells[i].until_frame = until_frame;
                return;
            }
            if self.bad_cells[i].until_frame < oldest {
                oldest = self.bad_cells[i].until_frame;
                free = i;
            }
            i += 1;
        }
        self.bad_cells[free] = BadCell { cell, until_frame };
    }

    fn routine_active(&self, handle: i64, kind: u8, now: i32) -> bool {
        let mut i = 0;
        while i < MAX_ROUTINES {
            let r = self.routines[i];
            if r.handle == handle && r.kind == kind && r.until_frame > now {
                return true;
            }
            i += 1;
        }
        false
    }

    fn mark_routine(&mut self, handle: i64, kind: u8, until_frame: i32) {
        let mut free = 0usize;
        let mut oldest = i32::MAX;
        let mut i = 0;
        while i < MAX_ROUTINES {
            if self.routines[i].handle == handle {
                self.routines[i] = TrackedUnit {
                    handle,
                    kind,
                    until_frame,
                };
                return;
            }
            if self.routines[i].until_frame < oldest {
                oldest = self.routines[i].until_frame;
                free = i;
            }
            i += 1;
        }
        self.routines[free] = TrackedUnit {
            handle,
            kind,
            until_frame,
        };
    }

    /// Updates tracked repair progress for `handle` at current `hp_pct` (0..=100).
    /// Returns `true` only when the building needs a `ToggleRepair` order:
    /// - Clears tracking once fully repaired (`hp_pct >= 98`).
    /// - Keeps tracking active (returns `false`) while HP is rising or within
    ///   180 frames of the last toggle so we never accidentally toggle repair off.
    /// - Allows a retry if HP failed to rise after 180 frames (e.g. out of funds).
    fn needs_repair_toggle(&mut self, handle: i64, hp_pct: i32, now: i32) -> bool {
        let mut i = 0;
        while i < MAX_REPAIR_TRACK {
            if self.repairs[i].handle == handle {
                if hp_pct >= 98 {
                    self.repairs[i] = TrackedRepair::EMPTY;
                    return false;
                }
                if hp_pct > self.repairs[i].last_hp {
                    self.repairs[i].last_hp = hp_pct;
                    self.repairs[i].toggled_frame = now;
                    return false;
                }
                if now.saturating_sub(self.repairs[i].toggled_frame) < 180 {
                    return false;
                }
                return hp_pct < 85;
            }
            i += 1;
        }
        hp_pct > 0 && hp_pct < 85
    }

    fn mark_repair(&mut self, handle: i64, hp_pct: i32, now: i32) {
        let mut free = 0usize;
        let mut oldest = i32::MAX;
        let mut i = 0;
        while i < MAX_REPAIR_TRACK {
            if self.repairs[i].handle == handle {
                self.repairs[i].last_hp = hp_pct;
                self.repairs[i].toggled_frame = now;
                return;
            }
            if self.repairs[i].handle == NO_HANDLE {
                free = i;
                break;
            }
            if self.repairs[i].toggled_frame < oldest {
                oldest = self.repairs[i].toggled_frame;
                free = i;
            }
            i += 1;
        }
        self.repairs[free] = TrackedRepair {
            handle,
            last_hp: hp_pct,
            toggled_frame: now,
        };
    }
}

static STATE: CellState<BotState> = CellState::new(BotState::new());

// ------------------------------------------------------------ Small helpers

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
    match Rules::get(section, key, &mut buf) {
        Ok(val) => matches!(
            val.trim().as_bytes().first().copied(),
            Some(b'y' | b'Y' | b't' | b'T' | b'1')
        ),
        Err(_) => false,
    }
}

fn rule_nonempty(section: &str, key: &str) -> bool {
    let mut buf = [0u8; 48];
    match Rules::get(section, key, &mut buf) {
        Ok(val) => {
            let t = val.trim();
            !t.is_empty() && !eq_ignore_ascii_case(t, "none")
        }
        Err(_) => false,
    }
}

fn rule_int(section: &str, key: &str, default: i32) -> i32 {
    let mut buf = [0u8; 24];
    let Ok(val) = Rules::get(section, key, &mut buf) else {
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
    let category = get(ty, Prop::Category).unwrap_or(-1) as i8;
    let cost = get(ty, Prop::Cost).unwrap_or(0) as i32;
    let power = get(ty, Prop::Power).unwrap_or(0) as i32;
    let strength = get(ty, Prop::Strength).unwrap_or(0) as i32;
    let mut roles: u16 = 0;
    let mut range: i32 = 0;
    let mut tech_level: i16 = 0;

    let mut name_buf = [0u8; 48];
    if let Ok(sec) = name_of(NameKind::TechnoType, ty.id(), &mut name_buf) {
        tech_level = rule_int(sec, "TechLevel", 1) as i16;
        let has_primary = rule_nonempty(sec, "Primary");

        let mut weapon_buf = [0u8; 48];
        if let Ok(weapon_name) = Rules::get(sec, "Primary", &mut weapon_buf) {
            let wname = weapon_name.trim();
            if !wname.is_empty() && !eq_ignore_ascii_case(wname, "none") {
                if let Ok(wref) = TypeRef::weapon(wname) {
                    range = get(wref, Prop::Range).unwrap_or(0) as i32;
                }
                let mut proj_buf = [0u8; 48];
                if let Ok(proj) = Rules::get(wname, "Projectile", &mut proj_buf) {
                    let pname = proj.trim();
                    if !pname.is_empty() && rule_yes(pname, "AA") {
                        roles |= ROLE_ANTI_AIR;
                    }
                }
            }
        }
        // Check secondary weapon AA too.
        let mut sec_weapon_buf = [0u8; 48];
        if let Ok(weapon_name) = Rules::get(sec, "Secondary", &mut sec_weapon_buf) {
            let wname = weapon_name.trim();
            if !wname.is_empty() && !eq_ignore_ascii_case(wname, "none") {
                let mut proj_buf = [0u8; 48];
                if let Ok(proj) = Rules::get(wname, "Projectile", &mut proj_buf) {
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
                let build_cat = Rules::get(sec, "BuildCat", &mut cat_buf).unwrap_or("").trim();
                if rule_yes(sec, "ConstructionYard") {
                    roles |= ROLE_CONYARD;
                }
                if power > 0 && !rule_yes(sec, "ConstructionYard") && !rule_yes(sec, "Refinery") {
                    roles |= ROLE_POWER;
                }
                if rule_yes(sec, "Refinery")
                    || rule_yes(sec, "ResourceDestination")
                    || (eq_ignore_ascii_case(build_cat, "Resource") && rule_int(sec, "Storage", 0) > 0)
                {
                    roles |= ROLE_REFINERY;
                }
                if rule_yes(sec, "Radar") || rule_yes(sec, "SpySat") {
                    roles |= ROLE_RADAR;
                }
                if rule_nonempty(sec, "SuperWeapon") {
                    roles |= ROLE_SUPERWEAPON;
                }
                let mut fac_buf = [0u8; 32];
                if let Ok(fac) = Rules::get(sec, "Factory", &mut fac_buf) {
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
                if (eq_ignore_ascii_case(build_cat, "Combat") || rule_yes(sec, "IsBaseDefense"))
                    && has_primary
                    && (roles
                        & (ROLE_CONYARD | ROLE_POWER | ROLE_REFINERY | ROLE_SUPERWEAPON))
                        == 0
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
            let deploys_to_cy = Rules::get(sec, "DeploysInto", &mut deploy_buf)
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
            if rule_yes(sec, "Infiltrate")
                || rule_yes(sec, "Agent")
                || rule_yes(sec, "Engineer")
            {
                roles |= ROLE_SPY_OR_ENG;
            } else if has_primary && cost > 0 {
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
        range,
        tech_level,
    }
}

// ------------------------------------------------------------ Logging helper

struct Line {
    buf: [u8; 160],
    len: usize,
}

impl Line {
    const fn new() -> Self {
        Self {
            buf: [0; 160],
            len: 0,
        }
    }

    fn text(&mut self, s: &str) -> &mut Self {
        let bytes = s.as_bytes();
        let avail = self.buf.len().saturating_sub(self.len);
        let take = bytes.len().min(avail);
        self.buf[self.len..self.len + take].copy_from_slice(&bytes[..take]);
        self.len += take;
        self
    }

    fn num(&mut self, mut n: i64) -> &mut Self {
        if n < 0 {
            self.text("-");
            n = n.saturating_neg();
        }
        let mut digits = [0u8; 20];
        let mut count = 0;
        if n == 0 {
            digits[0] = b'0';
            count = 1;
        } else {
            while n > 0 && count < digits.len() {
                digits[count] = b'0' + (n % 10) as u8;
                n /= 10;
                count += 1;
            }
        }
        while count > 0 {
            count -= 1;
            if self.len < self.buf.len() {
                self.buf[self.len] = digits[count];
                self.len += 1;
            }
        }
        self
    }

    fn log(&self) {
        if let Ok(s) = core::str::from_utf8(&self.buf[..self.len]) {
            log(s);
        }
    }
}

// ------------------------------------------------------------ Core tick

fn init_once(st: &mut BotState) -> bool {
    if st.initialized {
        return st.house != NO_HANDLE;
    }
    let seat = get(Global, Prop::SeatHouse).unwrap_or(NO_HANDLE);
    if seat == NO_HANDLE {
        return false;
    }
    st.initialized = true;
    st.house = seat;
    let _ = Trigger::on(Event::ORDER_REFUSED)
        .house(House(seat))
        .enqueue(ON_ORDER_REFUSED)
        .done();
    let idx = get(House(seat), Prop::Index).unwrap_or(-1);
    Line::new()
        .text("autoplay-bot: ready on house ")
        .num(idx)
        .log();
    true
}

fn on_order_refused(r: &EventRecord) {
    let st = STATE.get_mut();
    if r.house != st.house {
        return;
    }
    if r.value == Command::PlaceReadyBuilding as i64 && r.value2 == RefuseReason::CANNOT_PLACE {
        let cell = if r.cell != NO_HANDLE {
            r.cell
        } else {
            st.last_place_cell
        };
        st.mark_bad_cell(cell, frame().saturating_add(240));
    }
}

fn tick() {
    let st = STATE.get_mut();
    if !init_once(st) {
        return;
    }
    let house = House(st.house);
    if get(house, Prop::IsDefeated).unwrap_or(1) != 0 {
        return;
    }
    let now = frame();

    // 1. Scan our own live on-map objects once per tick.
    let mut yards = 0u16;
    let mut powers = 0u16;
    let mut refineries = 0u16;
    let mut barracks = 0u16;
    let mut war_factories = 0u16;
    let mut radars = 0u16;
    let mut tech_labs = 0u16;
    let mut airpads = 0u16;
    let mut defenses = 0u16;
    let mut superweapons = 0u16;
    let mut harvesters = 0u16;
    let mut infantry_count = 0u16;
    let mut vehicle_count = 0u16;
    let mut aircraft_count = 0u16;

    let mut mcv = Techno(NO_HANDLE);
    let mut yard_cell = Cell(NO_HANDLE);
    let mut combat_units = [Techno(NO_HANDLE); 48];
    let mut combat_len = 0usize;
    let mut idle_harvesters = [Techno(NO_HANDLE); 4];
    let mut idle_harv_len = 0usize;
    let mut spy_or_eng = [Techno(NO_HANDLE); 4];
    let mut spy_len = 0usize;
    let mut damaged_building = Techno(NO_HANDLE);
    let mut damaged_hp = 100i32;

    let mut obj_find = Find::objects()
        .owned_by(house)
        .where_prop(Prop::OnMap, Op::Eq, 1);
    let mut page = [NO_HANDLE; 32];
    let mut after = 0;
    for _ in 0..8 {
        if budget_left() < BUDGET_GUARD {
            break;
        }
        let Ok((count, next)) = obj_find.page(&mut page, after) else {
            break;
        };
        for &raw in &page[..count] {
            if budget_left() < BUDGET_MICRO_GUARD {
                break;
            }
            let unit = Techno(raw);
            let Ok(ty) = unit.type_ref() else { continue };
            let Some(info) = st.classify_type(ty) else {
                continue;
            };
            if info.category == Category::Building as i8 {
                if info.has(ROLE_CONYARD) {
                    yards += 1;
                    if yard_cell.is_none() {
                        if let Ok(c) = get(unit, Prop::Cell) {
                            yard_cell = Cell(c);
                        }
                    }
                }
                if info.has(ROLE_POWER) {
                    powers += 1;
                }
                if info.has(ROLE_REFINERY) {
                    refineries += 1;
                }
                if info.has(ROLE_BARRACKS) {
                    barracks += 1;
                }
                if info.has(ROLE_WAR_FACTORY) {
                    war_factories += 1;
                }
                if info.has(ROLE_RADAR) {
                    radars += 1;
                }
                if info.has(ROLE_TECH_LAB) {
                    tech_labs += 1;
                }
                if info.has(ROLE_AIRPAD) {
                    airpads += 1;
                }
                if info.has(ROLE_DEFENSE) {
                    defenses += 1;
                }
                if info.has(ROLE_SUPERWEAPON) {
                    superweapons += 1;
                }
                if st.base_cell == NO_HANDLE {
                    if let Ok(c) = get(unit, Prop::Cell) {
                        st.base_cell = c;
                    }
                }
                if !info.has(ROLE_WALL_OR_GATE) {
                    let hp = get(unit, Prop::HealthPercent).unwrap_or(100) as i32;
                    if st.needs_repair_toggle(raw, hp, now) && damaged_building.is_none() {
                        damaged_building = unit;
                        damaged_hp = hp;
                    }
                }
            } else if info.has(ROLE_MCV) {
                if mcv.is_none() {
                    mcv = unit;
                }
                if st.base_cell == NO_HANDLE {
                    if let Ok(c) = get(unit, Prop::Cell) {
                        st.base_cell = c;
                    }
                }
            } else if info.has(ROLE_HARVESTER) {
                harvesters += 1;
                if info.has(ROLE_REFINERY) {
                    refineries += 1;
                }
                if idle_harv_len < idle_harvesters.len() {
                    let mission = get(unit, Prop::Mission).unwrap_or(0);
                    let moving = get(unit, Prop::Moving).unwrap_or(0);
                    if (mission == Mission::Guard as i64 || mission == Mission::AreaGuard as i64)
                        && moving == 0
                    {
                        idle_harvesters[idle_harv_len] = unit;
                        idle_harv_len += 1;
                    }
                }
            } else if info.has(ROLE_SPY_OR_ENG) {
                infantry_count += 1;
                if spy_len < spy_or_eng.len() {
                    spy_or_eng[spy_len] = unit;
                    spy_len += 1;
                }
            } else if info.has(ROLE_COMBAT) {
                if info.category == Category::Infantry as i8 {
                    infantry_count += 1;
                } else if info.category == Category::Vehicle as i8 {
                    vehicle_count += 1;
                } else if info.category == Category::Aircraft as i8 {
                    aircraft_count += 1;
                }
                if combat_len < combat_units.len() {
                    combat_units[combat_len] = unit;
                    combat_len += 1;
                }
            }
        }
        if next == 0 {
            break;
        }
        after = next;
    }

    if yards > 0 {
        st.deploy_tries = 0;
    }
    if !yard_cell.is_none() {
        st.base_cell = yard_cell.0;
    }

    // 2. Deploy MCV if we have no construction yard.
    if yards == 0 && !mcv.is_none() {
        deploy_mcv(st, house, mcv, now);
        return;
    }

    let base_cell = Cell(st.base_cell);
    if base_cell.is_none() {
        return;
    }

    let money = house.money().unwrap_or(0);
    let power_out = get(house, Prop::PowerOutput).unwrap_or(0);
    let power_drain = get(house, Prop::PowerDrain).unwrap_or(0);
    let low_power = get(house, Prop::LowPower).unwrap_or(0) != 0;
    let power_margin = power_out - power_drain;

    // 3. Auto-repair damaged building when affordable (toggle once and monitor HP).
    if !damaged_building.is_none() && money >= 250 {
        let targets = [damaged_building];
        if house.order(&Order::toggle_repair(&targets)).is_ok() {
            st.mark_repair(damaged_building.0, damaged_hp, now);
        }
    }

    // 4. Send idle harvesters back to nearest ore.
    if idle_harv_len > 0 && budget_left() >= BUDGET_GUARD {
        if let Some(ore_cell) = find_nearest_ore(house, base_cell) {
            let _ = house.order(&Order::harvest(&idle_harvesters[..idle_harv_len], ore_cell));
        }
    }

    // 5. Place ready buildings / defenses before queuing new ones.
    if budget_left() >= BUDGET_GUARD {
        handle_ready_buildings(st, house, base_cell, now);
    }

    // 6. Discover currently buildable types and run macro build/production.
    if budget_left() >= BUDGET_GUARD {
        let mut buildable = [TypeInfo::EMPTY; 48];
        let bcount = collect_buildable(st, house, &mut buildable);
        let bslice = &buildable[..bcount];

        let counts = BaseCounts {
            powers,
            refineries,
            barracks,
            war_factories,
            radars,
            tech_labs,
            airpads,
            defenses,
            superweapons,
            harvesters,
            infantry: infantry_count,
            vehicles: vehicle_count,
            aircraft: aircraft_count,
        };
        queue_structures(house, bslice, counts, money, low_power, power_margin);
        queue_units(st, house, bslice, counts, money);
    }

    // 7. Combat, base defense, superweapons, and RFC 0.6.5 micro routines.
    if budget_left() >= BUDGET_GUARD {
        run_combat_and_micro(
            st,
            house,
            base_cell,
            &combat_units[..combat_len],
            &spy_or_eng[..spy_len],
            now,
        );
    }

    if now - st.last_status_frame >= 600 {
        st.last_status_frame = now;
        Line::new()
            .text("autoplay-bot: f=")
            .num(i64::from(now))
            .text(" $=")
            .num(money)
            .text(" bld=")
            .num(i64::from(
                yards + powers + refineries + barracks + war_factories + radars + tech_labs,
            ))
            .text(" army=")
            .num(combat_len as i64)
            .text(" routines=")
            .num(i64::from(st.routines_attached))
            .log();
    }
}

#[derive(Clone, Copy)]
struct BaseCounts {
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

fn deploy_mcv(st: &mut BotState, house: House, mcv: Techno, now: i32) {
    if st.last_deploy_frame != 0 && now - st.last_deploy_frame < 45 {
        return;
    }
    st.deploy_tries += 1;
    let units = [mcv];
    if st.deploy_tries > 2 && st.deploy_tries % 3 == 0 {
        if let Ok(at) = get(mcv, Prop::Cell).map(Cell) {
            let step = (2 + (st.deploy_tries / 3).min(4) * 2) as u16;
            let to = if (st.deploy_tries / 3) % 2 == 1 {
                Cell::at(at.x().saturating_add(step), at.y().saturating_add(step))
            } else {
                Cell::at(at.x().saturating_sub(step), at.y().saturating_sub(step))
            };
            let _ = house.order(&Order::move_to(&units, to));
            st.last_deploy_frame = now.max(1);
            return;
        }
    }
    if house.order(&Order::deploy_mcv(&units)).is_ok() {
        st.last_deploy_frame = now.max(1);
    }
}

fn collect_buildable(st: &mut BotState, house: House, out: &mut [TypeInfo]) -> usize {
    let mut find = Find::types(TypeRef::any(NameKind::TechnoType))
        .seen_by(house)
        .where_prop(Prop::Buildable, Op::Eq, 1);
    let mut page = [NO_HANDLE; 32];
    let mut after = 0;
    let mut len = 0;
    for _ in 0..4 {
        if len >= out.len() || budget_left() < BUDGET_MICRO_GUARD {
            break;
        }
        let Ok((count, next)) = find.page(&mut page, after) else {
            break;
        };
        for &raw in &page[..count] {
            if len >= out.len() || budget_left() < BUDGET_MICRO_GUARD {
                break;
            }
            if let Some(info) = st.classify_type(TypeRef(raw)) {
                out[len] = info;
                len += 1;
            }
        }
        if next == 0 {
            break;
        }
        after = next;
    }
    len
}

fn handle_ready_buildings(st: &mut BotState, house: House, base_cell: Cell, now: i32) {
    for (ready_prop, type_prop, radius) in [
        (Prop::Factory_Building_Ready, Prop::Factory_Building_Type, 14),
        (Prop::Factory_Defense_Ready, Prop::Factory_Defense_Type, 16),
    ] {
        if get(house, ready_prop).unwrap_or(0) == 0 {
            continue;
        }
        let product = TypeRef(get(house, type_prop).unwrap_or(NO_HANDLE));
        if product.is_none() {
            continue;
        }
        if let Some(cell) = pick_placement_cell(st, house, product, base_cell, radius, now) {
            st.last_place_cell = cell.0;
            let _ = house.order(&Order::place_ready_building(product, cell));
        }
    }
}

fn pick_placement_cell(
    st: &BotState,
    house: House,
    building: TypeRef,
    base_cell: Cell,
    radius_cells: i32,
    now: i32,
) -> Option<Cell> {
    let mut find = Find::cells()
        .near(base_cell, radius_cells * 256)
        .of_type(building)
        .seen_by(house)
        .where_prop(Prop::Placeable, Op::Eq, 1);
    let mut page = [NO_HANDLE; 48];
    let mut after = 0;
    let mut best = NO_HANDLE;
    let mut best_score = i64::MAX;
    for _ in 0..4 {
        if budget_left() < BUDGET_MICRO_GUARD {
            break;
        }
        let Ok((count, next)) = find.page(&mut page, after) else {
            break;
        };
        for &raw in &page[..count] {
            if st.is_bad_cell(raw, now) {
                continue;
            }
            let c = Cell(raw);
            let dx = i64::from(c.x()) - i64::from(base_cell.x());
            let dy = i64::from(c.y()) - i64::from(base_cell.y());
            let dist2 = dx * dx + dy * dy;
            // Prefer tidy spacing ~5-7 cells from the ConYard.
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
                    if affordable && i64::from(b.cost) > money + 200 {
                        true
                    } else if affordable == (i64::from(b.cost) <= money + 200) {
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

fn queue_structures(
    house: House,
    buildable: &[TypeInfo],
    c: BaseCounts,
    money: i64,
    low_power: bool,
    power_margin: i64,
) {
    let bld_busy = get(house, Prop::Factory_Building_Queued).unwrap_or(0) != 0
        || get(house, Prop::Factory_Building_Ready).unwrap_or(0) != 0;
    if !bld_busy {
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
        } else if c.superweapons == 0 && power_margin >= 150 && money >= 3500 {
            pick_cheapest(buildable, ROLE_SUPERWEAPON, Category::Building as i8)
        } else if power_margin < 100 && c.powers < 6 && money >= 800 {
            pick_best_power(buildable, money)
        } else {
            None
        };
        if let Some(info) = want {
            let _ = house.order(&Order::queue_production(TypeRef(info.raw)));
        }
    }

    let def_busy = get(house, Prop::Factory_Defense_Queued).unwrap_or(0) != 0
        || get(house, Prop::Factory_Defense_Ready).unwrap_or(0) != 0;
    if !def_busy && c.war_factories > 0 && c.defenses < 4 && money >= 1100 && power_margin >= 60 {
        // Alternate ground defense and anti-air defense when available.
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
            let _ = house.order(&Order::queue_production(TypeRef(info.raw)));
        }
    }
}

fn queue_units(
    st: &mut BotState,
    house: House,
    buildable: &[TypeInfo],
    c: BaseCounts,
    money: i64,
) {
    // Release any completed mobile products first.
    if get(house, Prop::Factory_Infantry_Ready).unwrap_or(0) != 0 {
        let _ = house.order(&Order::take_product(KIND_INFANTRY));
    }
    if get(house, Prop::Factory_Vehicle_Ready).unwrap_or(0) != 0 {
        let _ = house.order(&Order::take_product(KIND_VEHICLE));
    }
    if get(house, Prop::Factory_Aircraft_Ready).unwrap_or(0) != 0 {
        let _ = house.order(&Order::take_product(KIND_AIRCRAFT));
    }

    let cyc = st.train_cycle;
    st.train_cycle = cyc.wrapping_add(1);

    // Vehicle factory: harvesters first (2 per refinery, up to 4), then combat armor.
    let veh_queued = get(house, Prop::Factory_Vehicle_Queued).unwrap_or(0);
    let harv_target = (c.refineries * 2).clamp(1, 4);
    if veh_queued == 0 && c.war_factories > 0 {
        if c.harvesters < harv_target && money >= 1000 {
            if let Some(harv) = pick_cheapest(buildable, ROLE_HARVESTER, Category::Vehicle as i8) {
                let _ = house.order(&Order::queue_production(TypeRef(harv.raw)));
            }
        } else if c.vehicles < 18 && money >= 700 {
            if let Some(veh) = pick_combat_unit(buildable, Category::Vehicle as i8, money, cyc) {
                let _ = house.order(&Order::queue_production(TypeRef(veh.raw)));
            }
        }
    }

    // Infantry factory: balanced combat infantry + occasional spy/engineer.
    let inf_queued = get(house, Prop::Factory_Infantry_Queued).unwrap_or(0);
    if inf_queued == 0 && c.barracks > 0 && c.infantry < 14 && money >= 450 {
        let pick = if cyc % 9 == 0 && money >= 1200 {
            pick_cheapest(buildable, ROLE_SPY_OR_ENG, Category::Infantry as i8)
                .or_else(|| pick_combat_unit(buildable, Category::Infantry as i8, money, cyc))
        } else {
            pick_combat_unit(buildable, Category::Infantry as i8, money, cyc)
        };
        if let Some(inf) = pick {
            let _ = house.order(&Order::queue_production(TypeRef(inf.raw)));
        }
    }

    // Aircraft factory: build combat aircraft once airpad stands.
    let air_queued = get(house, Prop::Factory_Aircraft_Queued).unwrap_or(0);
    if air_queued == 0 && c.airpads > 0 && c.aircraft < 4 && money >= 1200 {
        if let Some(air) = pick_combat_unit(buildable, Category::Aircraft as i8, money, cyc) {
            let _ = house.order(&Order::queue_production(TypeRef(air.raw)));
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
    // Mix heavier/higher-tech units when rich with lighter anti-air / core units.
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

fn is_offensive_strike_sw(sw_ty: TypeRef) -> bool {
    let mut name_buf = [0u8; 48];
    let Ok(sec) = name_of(NameKind::SuperWeapon, sw_ty.id(), &mut name_buf) else {
        return false;
    };
    let mut kind_buf = [0u8; 32];
    let Ok(kind) = Rules::get(sec, "Type", &mut kind_buf) else {
        return false;
    };
    let t = kind.trim();
    eq_ignore_ascii_case(t, "MultiMissile")
        || eq_ignore_ascii_case(t, "LightningStorm")
        || eq_ignore_ascii_case(t, "PsychicDominator")
        || eq_ignore_ascii_case(t, "GeneticMutator")
}

fn find_visible_enemy(
    house: House,
    near: Option<(Cell, i32)>,
    buildings_only: bool,
) -> Option<(Techno, Cell)> {
    let mut find = Find::objects()
        .seen_by(house)
        .where_prop(Prop::OnMap, Op::Eq, 1)
        .where_prop(Prop::Visible, Op::Eq, 1)
        .where_prop(Prop::HealthPercent, Op::Gt, 0)
        .where_prop(Prop::Relation, Op::Eq, Relation::Enemy as i64);
    if buildings_only {
        find = find.where_prop(Prop::Category, Op::Eq, Category::Building as i64);
    }
    if let Some((center, radius)) = near {
        find = find.near(center, radius);
    }
    let mut page = [NO_HANDLE; 32];
    let mut after = 0;
    for _ in 0..4 {
        if budget_left() < BUDGET_MICRO_GUARD {
            break;
        }
        let Ok((count, next)) = find.page(&mut page, after) else {
            break;
        };
        for &raw in &page[..count] {
            let obj = Techno(raw);
            if let Ok(c) = get(obj, Prop::Cell) {
                if c != NO_HANDLE {
                    return Some((obj, Cell(c)));
                }
            }
        }
        if next == 0 {
            break;
        }
        after = next;
    }
    None
}

fn find_nearest_ore(house: House, base_cell: Cell) -> Option<Cell> {
    let mut find = Find::cells()
        .near(base_cell, 24 * 256)
        .seen_by(house)
        .where_prop(Prop::Ore, Op::Gt, 0);
    let mut page = [NO_HANDLE; 32];
    let mut after = 0;
    let mut best = NO_HANDLE;
    let mut best_d2 = i64::MAX;
    for _ in 0..4 {
        if budget_left() < BUDGET_MICRO_GUARD {
            break;
        }
        let Ok((count, next)) = find.page(&mut page, after) else {
            break;
        };
        for &raw in &page[..count] {
            let c = Cell(raw);
            let dx = i64::from(c.x()) - i64::from(base_cell.x());
            let dy = i64::from(c.y()) - i64::from(base_cell.y());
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

fn run_combat_and_micro(
    st: &mut BotState,
    house: House,
    base_cell: Cell,
    combat: &[Techno],
    spies: &[Techno],
    now: i32,
) {
    // 1. Check for visible enemies threatening our base (within 18 cells).
    // Only pull nearby or idle defenders so active distant attack waves stay committed.
    if let Some((_, threat_cell)) = find_visible_enemy(house, Some((base_cell, 18 * 256)), false) {
        let mut defenders = [Techno(NO_HANDLE); 16];
        let mut def_len = 0usize;
        for &u in combat {
            if def_len >= defenders.len() {
                break;
            }
            let hp = get(u, Prop::HealthPercent).unwrap_or(100);
            if hp < 45 {
                continue;
            }
            let near_base = get(u, Prop::Cell).ok().is_some_and(|raw| {
                let c = Cell(raw);
                let dx = i64::from(c.x()) - i64::from(base_cell.x());
                let dy = i64::from(c.y()) - i64::from(base_cell.y());
                dx * dx + dy * dy <= 26 * 26
            });
            let m = get(u, Prop::Mission).unwrap_or(0);
            let idle = m == Mission::Guard as i64
                || m == Mission::AreaGuard as i64
                || m == Mission::Stop as i64
                || m == Mission::Sleep as i64;
            if near_base || idle {
                defenders[def_len] = u;
                def_len += 1;
            }
        }
        if def_len > 0 {
            let _ = house.order(&Order::attack_move(&defenders[..def_len], threat_cell));
        }
    }

    // 2. Locate a visible enemy building or unit across the map.
    let enemy_bldg_pair = find_visible_enemy(house, None, true);
    let enemy_pair = enemy_bldg_pair.or_else(|| find_visible_enemy(house, None, false));
    let enemy_bldg = enemy_bldg_pair.map_or(NO_HANDLE, |(obj, _)| obj.0);
    let enemy_cell = enemy_pair.map(|(_, cell)| cell);

    // 3. Fire ready offensive strike superweapons at visible enemy targets.
    if let Some(target_cell) = enemy_cell {
        let mut sw_find = Find::super_weapons()
            .owned_by(house)
            .where_prop(Prop::Ready, Op::Eq, 1);
        let mut sws = [NO_HANDLE; 4];
        if let Ok((sw_count, _)) = sw_find.page(&mut sws, 0) {
            for &sw in &sws[..sw_count] {
                if let Ok(sw_ty) = get(Techno(sw), Prop::Type) {
                    let ty = TypeRef(sw_ty);
                    if is_offensive_strike_sw(ty) {
                        let _ = house.order(&Order::launch_super_weapon(ty, target_cell));
                    }
                }
            }
        }
    }

    // 4. Launch coordinated attack waves with healthy combat units.
    let wave_min = if now >= 1200 { 5 } else { 3 };
    if combat.len() >= wave_min && (st.last_attack_frame == 0 || now - st.last_attack_frame >= 240) {
        let mut healthy = [Techno(NO_HANDLE); 24];
        let mut h_len = 0usize;
        for &u in combat {
            if h_len >= healthy.len() {
                break;
            }
            if get(u, Prop::HealthPercent).unwrap_or(100) >= 50 {
                healthy[h_len] = u;
                h_len += 1;
            }
        }
        if let Some(target_cell) = enemy_cell {
            if h_len >= wave_min
                && house
                    .order(&Order::attack_move(&healthy[..h_len], target_cell))
                    .is_ok()
            {
                st.last_attack_frame = now.max(1);
            }
        } else if h_len >= 2 && (st.last_scout_frame == 0 || now - st.last_scout_frame >= 300) {
            // No visible enemy yet: send a scout pair along rotating offsets around the base.
            const OFFSETS: [(i32, i32); 4] = [(28, 28), (-28, 28), (28, -28), (-28, -28)];
            let (ox, oy) = OFFSETS[(st.scout_phase as usize) % OFFSETS.len()];
            st.scout_phase = st.scout_phase.wrapping_add(1);
            let tx = (i32::from(base_cell.x()) + ox).clamp(8, 120) as u16;
            let ty = (i32::from(base_cell.y()) + oy).clamp(8, 120) as u16;
            let _ = house.order(&Order::attack_move(&healthy[..2], Cell::at(tx, ty)));
            st.last_scout_frame = now.max(1);
        }
    }

    // 5. Attach RFC 0.6.5 engine-side micro routines (budget-checked).
    if budget_left() < BUDGET_MICRO_GUARD {
        return;
    }

    // Spy/Engineer approach toward visible enemy building.
    if enemy_bldg != NO_HANDLE {
        for &unit in spies {
            if budget_left() < BUDGET_MICRO_GUARD {
                break;
            }
            if st.routine_active(unit.0, RoutineKind::SpyApproach as u8, now) {
                continue;
            }
            let params = RoutineParams {
                hold_frames: 15,
                other: Techno(enemy_bldg),
                ..Default::default()
            };
            if Action::attach_routine(unit, RoutineKind::SpyApproach, params).is_ok() {
                st.mark_routine(unit.0, RoutineKind::SpyApproach as u8, now + 300);
                st.routines_attached += 1;
            }
        }
    }

    let mut attached_this_tick = 0usize;
    for &unit in combat {
        if attached_this_tick >= 6 || budget_left() < BUDGET_MICRO_GUARD {
            break;
        }
        let Ok(ty) = unit.type_ref() else { continue };
        let Some(info) = st.find_type(ty.0) else {
            continue;
        };

        if info.category == Category::Aircraft as i8 {
            if get(unit, Prop::Ammo).unwrap_or(0) > 0
                && !st.routine_active(unit.0, RoutineKind::AirSplit as u8, now)
            {
                let params = RoutineParams {
                    radius_cells: 16,
                    hold_frames: 15,
                    ..Default::default()
                };
                if Action::attach_routine(unit, RoutineKind::AirSplit, params).is_ok() {
                    st.mark_routine(unit.0, RoutineKind::AirSplit as u8, now + 300);
                    st.routines_attached += 1;
                    attached_this_tick += 1;
                }
            }
            continue;
        }

        // `HealthPercent` is 0..=100; routine `health_floor` is permille (0..=1000).
        let hp_pct = get(unit, Prop::HealthPercent).unwrap_or(100);
        // Damaged vehicle retreats toward base post.
        if info.category == Category::Vehicle as i8
            && hp_pct > 0
            && hp_pct < 42
            && !st.routine_active(unit.0, RoutineKind::Retreat as u8, now)
        {
            let params = RoutineParams {
                health_floor: 450,
                hold_frames: 15,
                post: base_cell,
                ..Default::default()
            };
            if Action::attach_routine(unit, RoutineKind::Retreat, params).is_ok() {
                st.mark_routine(unit.0, RoutineKind::Retreat as u8, now + 180);
                st.routines_attached += 1;
                attached_this_tick += 1;
            }
            continue;
        }

        // Long-range or fragile combat units kite when near enemies.
        if info.range >= 5 * 256
            && info.strength > 0
            && info.strength <= 350
            && !st.routine_active(unit.0, RoutineKind::Kite as u8, now)
        {
            let params = RoutineParams {
                health_floor: -1,
                standoff_cells: 4,
                radius_cells: 9,
                hold_frames: 15,
                ..Default::default()
            };
            if Action::attach_routine(unit, RoutineKind::Kite, params).is_ok() {
                st.mark_routine(unit.0, RoutineKind::Kite as u8, now + 240);
                st.routines_attached += 1;
                attached_this_tick += 1;
            }
        }
    }
}

vera20k_sdk::on_frame!(every = 15, tick);
vera20k_sdk::on_events!(
    ON_ORDER_REFUSED => on_order_refused,
);
