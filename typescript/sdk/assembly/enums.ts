// Additional ABI enums (appendix 8.3). Reserved entries still require a hasKind check.
export enum Source {
  Mod = 0,
  Map = 1,
  PhobosEffect = 2,
  Behavior = 3,
}

export enum Table {
  EventKind = 0,
  ActionKind = 1,
  Property = 2,
  NameKind = 3,
  Scope = 4,
  NodeKind = 5,
  ClientEvent = 6,
  ClientActionKind = 7,
  Enum = 8,
}

export enum LandType {
  Clear = 0,
  Road = 1,
  Water = 2,
  Rock = 3,
  Wall = 4,
  Tiberium = 5,
  Beach = 6,
  Rough = 7,
  Ice = 8,
  Railroad = 9,
  Tunnel = 10,
  Weeds = 11,
}

export enum Difficulty {
  Easy = 0,
  Normal = 1,
  Hard = 2,
}

export enum TagRepeat {
  OneTimeOr = 0,
  OneTimeAnd = 1,
  Repeating = 2,
}

export enum Rank {
  Rookie = 0,
  Veteran = 1,
  Elite = 2,
}

export enum SuperWeaponKind {
  MultiMissile = 0,
  IronCurtain = 1,
  LightningStorm = 2,
  ChronoSphere = 3,
  ChronoWarp = 4,
  ParaDrop = 5,
  AmerParaDrop = 6,
  PsychicDominator = 7,
  SpyPlane = 8,
  GeneticConverter = 9,
  ForceShield = 10,
  PsychicReveal = 11,
}

export enum Hold {
  TopLeft = 0,
  Top = 1,
  TopRight = 2,
  Left = 3,
  Middle = 4,
  Right = 5,
  BottomLeft = 6,
  Bottom = 7,
  BottomRight = 8,
}

export enum IniKind {
  Key = 0,
  Registry = 1,
  Event = 2,
}

export enum Domain {
  None = 0,
  Production = 1,
  Forces = 2,
  Abilities = 4,
  SuperWeapons = 8,
  All = 15,
}

export enum EngageResult {
  Ok = 0,
  Illegal = 1,
  OutOfRange = 2,
  NoDamage = 3,
}

export enum QueryScope {
  Objects = 0,
  Houses = 1,
  Cells = 2,
  Types = 3,
  Teams = 4,
  Triggers = 5,
  Tags = 6,
  Modifiers = 7,
  SuperWeapons = 8,
  Projectiles = 9,
}

export enum QueryArea {
  Map = 0,
  Circle = 1,
  Rect = 2,
}
