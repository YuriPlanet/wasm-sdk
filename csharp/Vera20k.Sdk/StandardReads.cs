namespace Vera20k;

// Provisional seat observations. Check Sim.LastStatus after each call. A zero result
// can also indicate missing authority, a hidden subject or an older host.
public static partial class Globals
{
    public static bool HasGroundGrid() => Sim.Get(Refs.Global, Prop.HasGroundGrid) != 0;
    public static long MapWidth() => Sim.Get(Refs.Global, Prop.MapWidth);
    public static long MapHeight() => Sim.Get(Refs.Global, Prop.MapHeight);
    public static long RulesDigest() => Sim.Get(Refs.Global, Prop.RulesDigest);
    public static bool RulesComplete() => Sim.Get(Refs.Global, Prop.RulesComplete) != 0;
    public static long PlayfieldWidth() => Sim.Get(Refs.Global, Prop.PlayfieldWidth);
    public static long PlayfieldHeight() => Sim.Get(Refs.Global, Prop.PlayfieldHeight);
    public static bool IsCampaign() => Sim.Get(Refs.Global, Prop.IsCampaign) != 0;
    /// <summary>Raw IEEE 754 double bits.</summary>
    public static long ConditionRedBits() => Sim.Get(Refs.Global, Prop.ConditionRedBits);
    /// <summary>Raw IEEE 754 single bits in the low 32 bits.</summary>
    public static long EngineerCaptureLevelBits() => Sim.Get(Refs.Global, Prop.EngineerCaptureLevelBits);
}

public static partial class House
{
    public static bool PowerBlackout(long house) => Sim.Get(house, Prop.PowerBlackout) != 0;
    public static long SpentCredits(long house) => Sim.Get(house, Prop.SpentCredits);
    public static long Earned(long house) => Sim.Get(house, Prop.Earned);
    public static bool PendingProductionCommands(long house) => Sim.Get(house, Prop.PendingProductionCommands) != 0;
    public static bool PendingPrimaryCommands(long house) => Sim.Get(house, Prop.PendingPrimaryCommands) != 0;
    public static long SpyClassEffectMask(long house) => Sim.Get(house, Prop.SpyClassEffectMask);
    public static long SuperNukeTarget(long house) => Sim.Get(house, Prop.SuperNukeTarget);
    public static long SuperEmpTarget(long house) => Sim.Get(house, Prop.SuperEmpTarget);
    public static long SuperPreferredTarget(long house) => Sim.Get(house, Prop.SuperPreferredTarget);
    public static long SuperPreferredKind(long house) => Sim.Get(house, Prop.SuperPreferredKind);
    public static bool HasWon(long house) => Sim.Get(house, Prop.HouseHasWon) != 0;
    public static bool HasLost(long house) => Sim.Get(house, Prop.HouseHasLost) != 0;
    /// <summary>0 for no outcome, 1 for victory or 2 for defeat.</summary>
    public static long Outcome(long house) => Sim.Get(house, Prop.HouseOutcome);
    public static long OutcomeTimerLeft(long house) => Sim.Get(house, Prop.HouseOutcomeTimerLeft);
    public static bool LeftGame(long house) => Sim.Get(house, Prop.HouseLeftGame) != 0;
    public static bool ToDie(long house) => Sim.Get(house, Prop.HouseToDie) != 0;
    public static bool CiviliansEvacuated(long house) => Sim.Get(house, Prop.HouseCiviliansEvacuated) != 0;
}

public static partial class Types
{
    public static long BuildDuration(long type) => Sim.Get(type, Prop.BuildDuration);
    public static long ExtraFactoryDuration(long type) => Sim.Get(type, Prop.ExtraFactoryDuration);
    public static long CurrentProducer(long type) => Sim.Get(type, Prop.CurrentProducer);
    public static long EngineerTargetFlags(long type) => Sim.Get(type, Prop.EngineerTargetFlags);
}

public static partial class Cell
{
    /// <summary>Visible resource stage plus one, in ore units.</summary>
    public static long OreStock(long cell) => Sim.Get(cell, Prop.OreStock);
    public static bool InPlayfield(long cell) => Sim.Get(cell, Prop.InPlayfield) != 0;
    public static long StrikeKind(long cell) => Sim.Get(cell, Prop.StrikeKind);
    public static long StrikeRadius(long cell) => Sim.Get(cell, Prop.StrikeRadius);
    public static bool VisibleCrate(long cell) => Sim.Get(cell, Prop.VisibleCrate) != 0;
    public static bool WallAt(long cell) => Sim.Get(cell, Prop.WallAt) != 0;
    public static long WallOwnerAt(long cell) => Sim.Get(cell, Prop.WallOwnerAt);
    public static bool NavalContactSensedAt(long cell) => Sim.Get(cell, Prop.NavalContactSensedAt) != 0;
    public static bool CellVisible(long cell) => Sim.Get(cell, Prop.CellVisible) != 0;
    public static bool GroundWalkable(long cell) => Sim.Get(cell, Prop.GroundWalkable) != 0;
    public static long WallUpperDamage(long cell) => Sim.Get(cell, Prop.WallUpperDamage);
    public static long RadiationLevel(long cell) => Sim.Get(cell, Prop.RadiationLevel);
    public static bool VisibleGasCloud(long cell) => Sim.Get(cell, Prop.VisibleGasCloud) != 0;
    public static long GasDensity(long cell) => Sim.Get(cell, Prop.GasDensity);
}

public static class Projectile
{
    public static long ImpactCell(long projectile) => Sim.Get(projectile, Prop.ImpactCell);
    public static bool Homing(long projectile) => Sim.Get(projectile, Prop.Homing) != 0;
}

public static class SuperWeapon
{
    /// <summary>Remaining charge frames, zero when ready or -1 when unavailable.</summary>
    public static long OwnSuperEta(long weapon) => Sim.Get(weapon, Prop.OwnSuperEta);
    public static long ChronoSourceCell(long weapon) => Sim.Get(weapon, Prop.ChronoSourceCell);
    public static bool SuperSuspended(long weapon) => Sim.Get(weapon, Prop.SuperSuspended) != 0;
    public static long SuperChargeDrainState(long weapon) => Sim.Get(weapon, Prop.SuperChargeDrainState);
    public static bool SuperOneTime(long weapon) => Sim.Get(weapon, Prop.SuperOneTime) != 0;
    public static bool SuperCanLose(long weapon) => Sim.Get(weapon, Prop.SuperCanLose) != 0;
    public static long SuperChargeOwner(long weapon) => Sim.Get(weapon, Prop.SuperChargeOwner);
    public static long SuperBuildingChargeCount(long weapon) => Sim.Get(weapon, Prop.SuperBuildingChargeCount);
}

public static partial class Techno
{
    public static bool ServiceLinkClear(long unit) => Sim.Get(unit, Prop.ServiceLinkClear) != 0;
    /// <summary>Current weapon index, or -1 when unarmed.</summary>
    public static int ActiveWeapon(long unit) => (int)Sim.Get(unit, Prop.ActiveWeapon);
    /// <summary>Garrison firing reach in cells. Zero when unoccupied or unarmed.</summary>
    public static long OccupiedReach(long unit) => Sim.Get(unit, Prop.OccupiedReach);
    public static long Controller(long unit) => Sim.Get(unit, Prop.Controller);
    public static bool ControlledByOwn(long unit) => Sim.Get(unit, Prop.ControlledByOwn) != 0;
    public static bool ControlImmune(long unit) => Sim.Get(unit, Prop.ControlImmune) != 0;
    public static long FactoryHandoff(long unit) => Sim.Get(unit, Prop.FactoryHandoff);
    public static long RepairBay(long unit) => Sim.Get(unit, Prop.RepairBay);
    public static bool Repairing(long unit) => Sim.Get(unit, Prop.Repairing) != 0;
    public static bool Warping(long unit) => Sim.Get(unit, Prop.Warping) != 0;
    public static long InvulnerabilityLeft(long unit) => Sim.Get(unit, Prop.InvulnerabilityLeft);
    public static bool BuildingRepairing(long unit) => Sim.Get(unit, Prop.BuildingRepairing) != 0;
    /// <summary>Estimated refund. Use the GrinderRefund event for actual credits.</summary>
    public static long GrinderRefund(long unit) => Sim.Get(unit, Prop.GrinderRefund);
    public static long RepairQuoteCost(long unit) => Sim.Get(unit, Prop.RepairQuoteCost);
    public static bool TeamScriptMember(long unit) => Sim.Get(unit, Prop.TeamScriptMember) != 0;
    public static bool CanRepackYard(long unit) => Sim.Get(unit, Prop.CanRepackYard) != 0;
    public static long AirSortieDock(long unit) => Sim.Get(unit, Prop.AirSortieDock);
    public static bool HasParasite(long unit) => Sim.Get(unit, Prop.HasParasite) != 0;
    public static long TankBunker(long unit) => Sim.Get(unit, Prop.TankBunker);
    public static bool OwnSellable(long unit) => Sim.Get(unit, Prop.OwnSellable) != 0;
    public static long ObservedWeaponRange(long unit) => Sim.Get(unit, Prop.ObservedWeaponRange);
    public static long ObservedMindControlRange(long unit) => Sim.Get(unit, Prop.ObservedMindControlRange);
    public static long StrikeNuclearDamage(long unit) => Sim.Get(unit, Prop.StrikeNuclearDamage);
    public static long StrikeLightningDamage(long unit) => Sim.Get(unit, Prop.StrikeLightningDamage);
    public static long StrikeDominatorDamage(long unit) => Sim.Get(unit, Prop.StrikeDominatorDamage);
    public static bool Spyable(long unit) => Sim.Get(unit, Prop.Spyable) != 0;
    public static long LiberationTarget(long unit) => Sim.Get(unit, Prop.LiberationTarget);
    public static bool RepairBayAvailable(long unit) => Sim.Get(unit, Prop.RepairBayAvailable) != 0;
    public static long UndeployOrigin(long unit) => Sim.Get(unit, Prop.UndeployOrigin);
    public static bool RepairBayVisitAvailable(long unit) => Sim.Get(unit, Prop.RepairBayVisitAvailable) != 0;
    public static bool BunkerEntryAvailable(long unit) => Sim.Get(unit, Prop.BunkerEntryAvailable) != 0;
    public static bool OwnGarrisonAvailable(long unit) => Sim.Get(unit, Prop.OwnGarrisonAvailable) != 0;
    public static bool VisibleBridgeNeedsRepair(long unit) => Sim.Get(unit, Prop.VisibleBridgeNeedsRepair) != 0;
    public static bool ControlledByForeign(long unit) => Sim.Get(unit, Prop.ControlledByForeign) != 0;
    public static long OwnLiberationController(long unit) => Sim.Get(unit, Prop.OwnLiberationController);
    public static bool VisibleEnemyInvulnerable(long unit) => Sim.Get(unit, Prop.VisibleEnemyInvulnerable) != 0;
    public static bool GrinderEnterAvailable(long unit) => Sim.Get(unit, Prop.GrinderEnterAvailable) != 0;
    public static bool VisiblePassiveStructure(long unit) => Sim.Get(unit, Prop.VisiblePassiveStructure) != 0;
    public static long OwnRearmStart(long unit) => Sim.Get(unit, Prop.OwnRearmStart);
    public static bool NavalContactVisible(long unit) => Sim.Get(unit, Prop.NavalContactVisible) != 0;
    public static bool IntelligenceContact(long unit) => Sim.Get(unit, Prop.IntelligenceContact) != 0;
    public static bool OwnPrimaryFactory(long unit) => Sim.Get(unit, Prop.OwnPrimaryFactory) != 0;
    public static bool OwnPrimarySelectable(long unit) => Sim.Get(unit, Prop.OwnPrimarySelectable) != 0;
    public static bool SuperActorObservable(long unit) => Sim.Get(unit, Prop.SuperActorObservable) != 0;
    public static bool OccupiableBuildings(long unit) => Sim.Get(unit, Prop.OccupiableBuildings) != 0;
    public static long IncomingShotCount(long unit) => Sim.Get(unit, Prop.IncomingShotCount);
    public static long IncomingShotMinFrames(long unit) => Sim.Get(unit, Prop.IncomingShotMinFrames);
    public static long IncomingShotDamage(long unit) => Sim.Get(unit, Prop.IncomingShotDamage);
    public static long IncomingShotWarhead(long unit) => Sim.Get(unit, Prop.IncomingShotWarhead);
    public static long IncomingShotImpactCell(long unit) => Sim.Get(unit, Prop.IncomingShotImpactCell);
    public static long IncomingShotSource(long unit) => Sim.Get(unit, Prop.IncomingShotSource);
    public static long IncomingShotProjectile(long unit) => Sim.Get(unit, Prop.IncomingShotProjectile);
    /// <summary>-1 for no incoming shot, 0 for unguided or 1 for homing.</summary>
    public static long IncomingShotHoming(long unit) => Sim.Get(unit, Prop.IncomingShotHoming);
    public static bool ForeignYard(long unit) => Sim.Get(unit, Prop.ForeignYard) != 0;
    public static bool RadiationExposed(long unit) => Sim.Get(unit, Prop.RadiationExposed) != 0;
    public static bool BerserkActive(long unit) => Sim.Get(unit, Prop.BerserkActive) != 0;
    public static long BerserkRemaining(long unit) => Sim.Get(unit, Prop.BerserkRemaining);
    public static bool TemporalTargeted(long unit) => Sim.Get(unit, Prop.TemporalTargeted) != 0;
    public static long TemporalWarpRemaining(long unit) => Sim.Get(unit, Prop.TemporalWarpRemaining);
    public static bool EmpActive(long unit) => Sim.Get(unit, Prop.EmpActive) != 0;
    public static long EmpRemaining(long unit) => Sim.Get(unit, Prop.EmpRemaining);
    public static bool Operational(long unit) => Sim.Get(unit, Prop.Operational) != 0;
    public static long OperationalReason(long unit) => Sim.Get(unit, Prop.OperationalReason);
    public static long EffectiveArmorMultiplier(long unit) => Sim.Get(unit, Prop.EffectiveArmorMultiplier);
    public static long EffectiveFirepowerMultiplier(long unit) => Sim.Get(unit, Prop.EffectiveFirepowerMultiplier);
    public static long EffectiveSpeedMultiplier(long unit) => Sim.Get(unit, Prop.EffectiveSpeedMultiplier);
    public static long EffectiveROFMultiplier(long unit) => Sim.Get(unit, Prop.EffectiveROFMultiplier);
    public static long EffectiveWeaponRangeMultiplier(long unit) => Sim.Get(unit, Prop.EffectiveWeaponRangeMultiplier);
    public static bool AttachEffectActive(long unit) => Sim.Get(unit, Prop.AttachEffectActive) != 0;
    public static long AttachEffectCount(long unit) => Sim.Get(unit, Prop.AttachEffectCount);
    public static long AttachEffectRemaining(long unit) => Sim.Get(unit, Prop.AttachEffectRemaining);
    public static long InvulnerabilityKind(long unit) => Sim.Get(unit, Prop.InvulnerabilityKind);
    public static bool ForceShieldActive(long unit) => Sim.Get(unit, Prop.ForceShieldActive) != 0;
    public static bool IronCurtainActive(long unit) => Sim.Get(unit, Prop.IronCurtainActive) != 0;
    public static bool Prone(long unit) => Sim.Get(unit, Prop.Prone) != 0;
    public static bool Webbed(long unit) => Sim.Get(unit, Prop.Webbed) != 0;
    public static long WebRemaining(long unit) => Sim.Get(unit, Prop.WebRemaining);
    public static long FearLevel(long unit) => Sim.Get(unit, Prop.FearLevel);
    public static bool Psycho(long unit) => Sim.Get(unit, Prop.Psycho) != 0;
}

public sealed unsafe partial class Query
{
    // Viewpoint and type are shared by the entire query, including earlier clauses.
    public Query CanReachBy(long actor) => SeenBy(actor).Where(Prop.CanReachBy, Op.Eq, 1);
    public Query PairCanTakeBuilding(long actor) => SeenBy(actor).Where(Prop.PairCanTakeBuilding, Op.Eq, 1);
    public Query CanGarrisonBy(long actor) => SeenBy(actor).Where(Prop.CanGarrisonBy, Op.Eq, 1);
    public Query ShoreReachBy(long actor) => SeenBy(actor).Where(Prop.ShoreReachBy, Op.Eq, 1);
    public Query GrinderAcceptBy(long actor) => SeenBy(actor).Where(Prop.GrinderAcceptBy, Op.Eq, 1);
    public Query CanControlNeutralBy(long actor) => SeenBy(actor).Where(Prop.CanControlNeutralBy, Op.Eq, 1);
    public Query CanDisarmOwnBombBy(long actor) => SeenBy(actor).Where(Prop.CanDisarmOwnBombBy, Op.Eq, 1);
    public Query SpyUniformMatchesVisibleEnemyBy(long actor) => SeenBy(actor).Where(Prop.SpyUniformMatchesVisibleEnemyBy, Op.Eq, 1);
    public Query OwnBunkerContact(long actor) => SeenBy(actor).Where(Prop.OwnBunkerContact, Op.Eq, 1);
    public Query OwnChronoEligible(long actor) => SeenBy(actor).Where(Prop.OwnChronoEligible, Op.Eq, 1);
    public Query OwnPrimarySameGroupBy(long actor) => SeenBy(actor).Where(Prop.OwnPrimarySameGroupBy, Op.Eq, 1);
    public Query BunkerEntryBy(long actor) => SeenBy(actor).Where(Prop.BunkerEntryBy, Op.Eq, 1);
    public Query EngineerTakesInOne(long actor) => SeenBy(actor).Where(Prop.EngineerTakesInOne, Op.Eq, 1);
    public Query ParasiteReachAgainst(long actor) => SeenBy(actor).Where(Prop.ParasiteReachAgainst, Op.Eq, 1);
    public Query CanEngageBy(long actor) => SeenBy(actor).Where(Prop.CanEngageBy, Op.Eq, 1);
    public Query C4PlantableBy(long actor) => SeenBy(actor).Where(Prop.C4PlantableBy, Op.Eq, 1);
    public Query CanHurtBy(long actor) => SeenBy(actor).Where(Prop.CanHurtBy, Op.Eq, 1);
    public Query CanFireAtBy(long actor) => SeenBy(actor).Where(Prop.CanFireAtBy, Op.Eq, 1);
    public Query EngineerRepairsBuildingBy(long actor) => SeenBy(actor).Where(Prop.EngineerRepairsBuildingBy, Op.Eq, 1);
    public Query BuildingPerimeterRows(long building) => SeenBy(building).Where(Prop.BuildingPerimeterRows, Op.Eq, 1);
    public Query KnownPlaceable(long buildingType) => OfType(buildingType).Where(Prop.KnownPlaceable, Op.Eq, 1);
    public Query ClearForDeploy(long buildingType) => OfType(buildingType).Where(Prop.ClearForDeploy, Op.Eq, 1);
    public Query WallSiteAdmits(long buildingType) => OfType(buildingType).Where(Prop.WallSiteAdmits, Op.Eq, 1);
    public Query PlacementAdmits(long buildingType) => OfType(buildingType).Where(Prop.PlacementAdmits, Op.Eq, 1);
    public Query EligibleFactory(long productType) => OfType(productType).Where(Prop.EligibleFactory, Op.Eq, 1);
    public Query DeployAdmitsAt(long actor, long buildingType) => SeenBy(actor).OfType(buildingType).Where(Prop.DeployAdmitsAt, Op.Eq, 1);
    public Query DeploySiteAdmits(long actor, long buildingType) => SeenBy(actor).OfType(buildingType).Where(Prop.DeploySiteAdmits, Op.Eq, 1);
    public Query SuperTargetAdmits(long superWeaponType) => OfType(superWeaponType).Where(Prop.SuperTargetAdmits, Op.Eq, 1);
    public Query SuperAffected(long superWeaponType) => OfType(superWeaponType).Where(Prop.SuperAffected, Op.Eq, 1);
    public Query SuperCaptureEligible(long superWeaponType) => OfType(superWeaponType).Where(Prop.SuperCaptureEligible, Op.Eq, 1);
}
