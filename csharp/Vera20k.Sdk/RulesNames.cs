namespace Vera20k;

// 这些名称由当前规则解析，不是数字 ID，也不是本地化显示名。
// Names are resolved by the active rules. These are neither numeric IDs nor localized labels.

/// <summary>原版步兵、载具、飞行单位和舰船的规则名。 Stock Red Alert 2 and Yuri's Revenge infantry, vehicle, aircraft and naval unit names.</summary>
public static class UnitNames
{
    // 步兵 / Infantry
    /// <summary>美国大兵。 GI (Allied infantry).</summary>
    public const string GI = "E1";
    /// <summary>苏军动员兵。 Soviet Conscript.</summary>
    public const string Conscript = "E2";
    /// <summary>重装大兵。 Guardian GI.</summary>
    public const string GuardianGI = "GGI";
    /// <summary>盟军工程师。 Allied Engineer.</summary>
    public const string AlliedEngineer = "ENGINEER";
    /// <summary>苏军工程师。 Soviet Engineer.</summary>
    public const string SovietEngineer = "SENGINEER";
    /// <summary>尤里工程师。 Yuri Engineer.</summary>
    public const string YuriEngineer = "YENGINEER";
    /// <summary>盟军警犬。 Allied Attack Dog.</summary>
    public const string AlliedAttackDog = "ADOG";
    /// <summary>苏军警犬。 Soviet Attack Dog.</summary>
    public const string SovietAttackDog = "DOG";
    /// <summary>磁暴步兵。 Tesla Trooper.</summary>
    public const string TeslaTrooper = "SHK";
    /// <summary>海豹突击队员。 Navy SEAL.</summary>
    public const string NavySeal = "GHOST";
    /// <summary>狙击手。 Sniper.</summary>
    public const string Sniper = "SNIPE";
    /// <summary>火箭飞行兵。 Rocketeer.</summary>
    public const string Rocketeer = "JUMPJET";
    /// <summary>间谍。 Spy.</summary>
    public const string Spy = "SPY";
    /// <summary>谭雅。 Tanya.</summary>
    public const string Tanya = "TANY";
    /// <summary>超时空军团兵。 Chrono Legionnaire.</summary>
    public const string ChronoLegionnaire = "CLEG";
    /// <summary>防空步兵。 Flak Trooper.</summary>
    public const string FlakTrooper = "FLAKT";
    /// <summary>鲍里斯。 Boris.</summary>
    public const string Boris = "BORIS";
    /// <summary>辐射工兵。 Desolator.</summary>
    public const string Desolator = "DESO";
    /// <summary>恐怖分子。 Terrorist.</summary>
    public const string Terrorist = "TERROR";
    /// <summary>尤里新兵。 Yuri Initiate.</summary>
    public const string Initiate = "INIT";
    /// <summary>狂兽人。 Brute.</summary>
    public const string Brute = "BRUTE";
    /// <summary>尤里复制人。 Yuri Clone.</summary>
    public const string YuriClone = "YURI";
    /// <summary>尤里改。 Yuri Prime.</summary>
    public const string YuriPrime = "YURIPR";
    /// <summary>病毒狙击手。 Virus sniper.</summary>
    public const string Virus = "VIRUS";
    /// <summary>特勤人员（任务单位）。 Secret Service agent (mission unit).</summary>
    public const string SecretService = "SSRV";

    // 地面载具 / Vehicles
    /// <summary>盟军基地车。 Allied Mobile Construction Vehicle (MCV).</summary>
    public const string AlliedMcv = "AMCV";
    /// <summary>苏军基地车。 Soviet Mobile Construction Vehicle (MCV).</summary>
    public const string SovietMcv = "SMCV";
    /// <summary>尤里基地车。 Yuri Mobile Construction Vehicle (MCV).</summary>
    public const string YuriMcv = "PCV";
    /// <summary>灰熊坦克。 Grizzly Battle Tank.</summary>
    public const string GrizzlyTank = "MTNK";
    /// <summary>犀牛坦克。 Rhino Heavy Tank.</summary>
    public const string RhinoTank = "HTNK";
    /// <summary>天启坦克。 Apocalypse Tank.</summary>
    public const string ApocalypseTank = "APOC";
    /// <summary>多功能步兵车。 Infantry Fighting Vehicle (IFV).</summary>
    public const string Ifv = "FV";
    /// <summary>防空履带车。 Flak Track.</summary>
    public const string FlakTrack = "HTK";
    /// <summary>狂风坦克。 Lasher Light Tank.</summary>
    public const string LasherTank = "LTNK";
    /// <summary>坦克杀手。 Tank Destroyer.</summary>
    public const string TankDestroyer = "TNKD";
    /// <summary>光棱坦克。 Prism Tank.</summary>
    public const string PrismTank = "SREF";
    /// <summary>磁能坦克。 Tesla Tank.</summary>
    public const string TeslaTank = "TTNK";
    /// <summary>战斗要塞。 Battle Fortress.</summary>
    public const string BattleFortress = "BFRT";
    /// <summary>幻影坦克。 Mirage Tank.</summary>
    public const string MirageTank = "MGTK";
    /// <summary>盖特坦克。 Gattling Tank.</summary>
    public const string GattlingTank = "YTNK";
    /// <summary>遥控坦克。 Robot Tank.</summary>
    public const string RobotTank = "ROBO";
    /// <summary>磁电坦克。 Magnetron.</summary>
    public const string Magnetron = "TELE";
    /// <summary>精神控制车。 Mastermind.</summary>
    public const string Mastermind = "MIND";
    /// <summary>神经突击车。 Chaos Drone.</summary>
    public const string ChaosDrone = "CAOS";
    /// <summary>恐怖机器人。 Terror Drone.</summary>
    public const string TerrorDrone = "DRON";
    /// <summary>自爆卡车。 Demolition Truck.</summary>
    public const string DemolitionTruck = "DTRUCK";
    /// <summary>V3 火箭发射车。 V3 Rocket Launcher.</summary>
    public const string V3Launcher = "V3";
    /// <summary>超时空采矿车。 Chrono Miner.</summary>
    public const string ChronoMiner = "CMIN";
    /// <summary>武装采矿车。 War Miner.</summary>
    public const string WarMiner = "HARV";
    /// <summary>奴隶矿场。 Slave Miner.</summary>
    public const string SlaveMiner = "SMIN";

    // 飞行单位 / Aircraft
    /// <summary>入侵者战机。 Harrier fighter.</summary>
    public const string Harrier = "ORCA";
    /// <summary>黑鹰战机。 Black Eagle fighter.</summary>
    public const string BlackEagle = "BEAG";
    /// <summary>夜鹰直升机。 NightHawk Transport helicopter.</summary>
    public const string NightHawk = "HIND";
    /// <summary>基洛夫空艇。 Kirov Airship.</summary>
    public const string KirovAirship = "ZEP";
    /// <summary>武装直升机（可部署）。 Siege Chopper (deployable).</summary>
    public const string SiegeChopper = "SCHP";
    /// <summary>镭射幽浮。 Floating Disc.</summary>
    public const string FloatingDisc = "DISK";

    // 海军单位 / Naval
    /// <summary>盟军两栖运输艇。 Allied Hover Transport (Landing Craft).</summary>
    public const string AlliedHoverTransport = "LCRF";
    /// <summary>苏军两栖运输艇。 Soviet Hover Transport (Armored Transport).</summary>
    public const string SovietHoverTransport = "SAPC";
    /// <summary>尤里两栖运输艇。 Yuri Hover Transport.</summary>
    public const string YuriHoverTransport = "YHVR";
    /// <summary>驱逐舰。 Destroyer.</summary>
    public const string Destroyer = "DEST";
    /// <summary>神盾巡洋舰。 Aegis Cruiser.</summary>
    public const string AegisCruiser = "AEGIS";
    /// <summary>航空母舰。 Aircraft Carrier.</summary>
    public const string AircraftCarrier = "CARRIER";
    /// <summary>海豚。 Dolphin.</summary>
    public const string Dolphin = "DLPH";
    /// <summary>海蝎。 Sea Scorpion.</summary>
    public const string SeaScorpion = "HYD";
    /// <summary>台风级攻击潜艇。 Typhoon Attack Submarine.</summary>
    public const string TyphoonSubmarine = "SUB";
    /// <summary>巨型乌贼。 Giant Squid.</summary>
    public const string GiantSquid = "SQD";
    /// <summary>无畏级战舰。 Dreadnought.</summary>
    public const string Dreadnought = "DRED";
    /// <summary>雷鸣攻击潜艇。 Boomer submarine.</summary>
    public const string Boomer = "BSUB";

    // 民用载具 / Civilian
    /// <summary>载货卡车。 Loaded cargo truck.</summary>
    public const string LoadedTruck = "TRUCKB";
    /// <summary>校车。 School bus.</summary>
    public const string SchoolBus = "BUS";
    /// <summary>皮卡车。 Pickup truck.</summary>
    public const string PickupTruck = "PICK";
}

/// <summary>原版建筑的规则名。 Stock building rules names.</summary>
public static class BuildingNames
{
    // 盟军 / Allied
    /// <summary>盟军建造厂。 Allied Construction Yard.</summary>
    public const string AlliedConstructionYard = "GACNST";
    /// <summary>盟军发电厂。 Allied Power Plant.</summary>
    public const string AlliedPowerPlant = "GAPOWR";
    /// <summary>盟军矿石精炼厂。 Allied Ore Refinery.</summary>
    public const string AlliedOreRefinery = "GAREFN";
    /// <summary>盟军兵营。 Allied Barracks.</summary>
    public const string AlliedBarracks = "GAPILE";
    /// <summary>盟军战车工厂。 Allied War Factory.</summary>
    public const string AlliedWarFactory = "GAWEAP";
    /// <summary>盟军造船厂。 Allied Shipyard.</summary>
    public const string AlliedShipyard = "GAYARD";
    /// <summary>盟军作战实验室。 Allied Battle Lab.</summary>
    public const string AlliedBattleLab = "GATECH";
    /// <summary>机枪碉堡。 Pillbox.</summary>
    public const string Pillbox = "GAPILL";
    /// <summary>爱国者导弹防空阵地。 Patriot Missile air-defense emplacement.</summary>
    public const string PatriotMissile = "NASAM";
    /// <summary>光棱塔。 Prism Tower.</summary>
    public const string PrismTower = "ATESLA";
    /// <summary>裂缝产生器。 Gap Generator.</summary>
    public const string GapGenerator = "GAGAP";
    /// <summary>间谍卫星上行站。 Spy Satellite Uplink.</summary>
    public const string SpySatelliteUplink = "GASPYSAT";
    /// <summary>天气控制器。 Weather Control Device building.</summary>
    public const string WeatherControlDevice = "GAWEAT";
    /// <summary>超时空传送仪建筑。 Chronosphere building.</summary>
    public const string Chronosphere = "GACSPH";

    // 苏军 / Soviet
    /// <summary>苏军建造厂。 Soviet Construction Yard.</summary>
    public const string SovietConstructionYard = "NACNST";
    /// <summary>磁能反应炉。 Tesla Reactor.</summary>
    public const string TeslaReactor = "NAPOWR";
    /// <summary>苏军矿石精炼厂。 Soviet Ore Refinery.</summary>
    public const string SovietOreRefinery = "NAREFN";
    /// <summary>苏军兵营。 Soviet Barracks.</summary>
    public const string SovietBarracks = "NAHAND";
    /// <summary>苏军战车工厂。 Soviet War Factory.</summary>
    public const string SovietWarFactory = "NAWEAP";
    /// <summary>苏军造船厂。 Soviet Shipyard.</summary>
    public const string SovietShipyard = "NAYARD";
    /// <summary>苏军作战实验室。 Soviet Battle Lab.</summary>
    public const string SovietBattleLab = "NATECH";
    /// <summary>苏军雷达站。 Soviet Radar Tower.</summary>
    public const string SovietRadar = "NARADR";
    /// <summary>哨戒炮。 Sentry Gun.</summary>
    public const string SentryGun = "NALASR";
    /// <summary>防空炮。 Flak Cannon.</summary>
    public const string FlakCannon = "NAFLAK";
    /// <summary>磁暴线圈。 Tesla Coil.</summary>
    public const string TeslaCoil = "TESLA";
    /// <summary>战斗碉堡。 Battle Bunker.</summary>
    public const string BattleBunker = "NABNKR";
    /// <summary>铁幕装置建筑。 Iron Curtain building.</summary>
    public const string IronCurtain = "NAIRON";
    /// <summary>核弹发射井。 Nuclear Missile Silo.</summary>
    public const string NuclearMissileSilo = "NAMISL";

    // 尤里阵营 / Yuri
    /// <summary>尤里建造厂。 Yuri Construction Yard.</summary>
    public const string YuriConstructionYard = "YACNST";
    /// <summary>生化反应炉。 Bio Reactor.</summary>
    public const string BioReactor = "YAPOWR";
    /// <summary>尤里矿石精炼厂。 Yuri Ore Refinery.</summary>
    public const string YuriOreRefinery = "YAREFN";
    /// <summary>尤里兵营。 Yuri Barracks.</summary>
    public const string YuriBarracks = "YABRCK";
    /// <summary>尤里战车工厂。 Yuri War Factory.</summary>
    public const string YuriWarFactory = "YAWEAP";
    /// <summary>尤里潜艇船坞。 Yuri Submarine Pen.</summary>
    public const string YuriSubmarinePen = "YAYARD";
    /// <summary>尤里作战实验室。 Yuri Battle Lab.</summary>
    public const string YuriBattleLab = "YATECH";
    /// <summary>盖特机炮。 Gattling Cannon.</summary>
    public const string GattlingCannon = "YAGGUN";
    /// <summary>心灵控制塔。 Psychic Tower.</summary>
    public const string PsychicTower = "YAPSYT";
    /// <summary>心灵探测器（尤里雷达）。 Psychic Sensor (Yuri radar building).</summary>
    public const string PsychicSensor = "NAPSIS";
    /// <summary>部队回收厂。 Grinder.</summary>
    public const string Grinder = "YAGRND";
    /// <summary>基因突变器建筑。 Genetic Mutator building.</summary>
    public const string GeneticMutator = "YAGNTC";
    /// <summary>心灵控制器建筑。 Psychic Dominator building.</summary>
    public const string PsychicDominator = "YAPPET";
}

/// <summary>常用原版武器的规则名。 Common stock weapon rules names.</summary>
public static class WeaponNames
{
    /// <summary>灰熊坦克的 105 毫米主炮。 Grizzly Tank's 105 mm main gun.</summary>
    public const string Cannon105Mm = "105mm";
    /// <summary>犀牛坦克的 120 毫米主炮。 Rhino Tank's 120 mm main gun.</summary>
    public const string Cannon120Mm = "120mm";
    /// <summary>天启坦克的 120 毫米主炮。 Apocalypse Tank's 120 mm main gun.</summary>
    public const string ApocalypseCannon = "120mmx";
    /// <summary>狂风坦克的主炮。 Lasher Tank's main gun.</summary>
    public const string LasherCannon = "ATGUN";
    /// <summary>美国大兵等步兵使用的 M60 机枪。 M60 machine gun used by GIs and other infantry.</summary>
    public const string M60 = "M60";
    /// <summary>动员兵的 M1 卡宾枪。 Conscript's M1 Carbine.</summary>
    public const string M1Carbine = "M1Carbine";
    /// <summary>尤里新兵的心灵攻击。 Yuri Initiate's Psychic Jab attack.</summary>
    public const string PsychicJab = "PsychicJab";
    /// <summary>磁暴步兵的电击武器。 Tesla Trooper's Electric Bolt attack.</summary>
    public const string ElectricBolt = "ElectricBolt";
    /// <summary>磁能坦克的电击武器。 Tesla Tank's Tank Bolt attack.</summary>
    public const string TankBolt = "TankBolt";
    /// <summary>防空步兵的对地武器。 Flak Trooper's ground-target weapon.</summary>
    public const string FlakGuyGun = "FlakGuyGun";
    /// <summary>防空履带车的对地武器。 Flak Track's ground-target weapon.</summary>
    public const string FlakTrackGun = "FlakTrackGun";
    /// <summary>多功能步兵车的默认导弹武器。 IFV's default missile weapon.</summary>
    public const string HoverMissile = "HoverMissile";
    /// <summary>狙击手的 AWP 狙击步枪。 Sniper's AWP rifle.</summary>
    public const string SniperRifle = "AWP";
    /// <summary>海豹突击队员的 MP5 冲锋枪。 Navy SEAL's MP5 submachine gun.</summary>
    public const string Mp5 = "MP5";
    /// <summary>入侵者战机的 Maverick 导弹。 Harrier fighter's Maverick missile.</summary>
    public const string Maverick = "Maverick";
}

/// <summary>常用原版弹头的规则名。 Common stock warhead rules names.</summary>
public static class WarheadNames
{
    /// <summary>穿甲弹头。 Armor-piercing warhead.</summary>
    public const string ArmorPiercing = "AP";
    /// <summary>高爆弹头。 High-explosive warhead.</summary>
    public const string HighExplosive = "HE";
    /// <summary>轻武器弹头。 Small-arms warhead.</summary>
    public const string SmallArms = "SA";
    /// <summary>火焰伤害弹头。 Fire-damage warhead.</summary>
    public const string Fire = "Fire";
    /// <summary>原版用于绝对伤害的特殊弹头。 Special stock warhead used for absolute damage.</summary>
    public const string Super = "Super";
}

/// <summary>常用原版弹体的规则名。 Common stock projectile rules names.</summary>
public static class ProjectileNames
{
    /// <summary>火炮使用的炮弹弹体。 Cannon shell projectile.</summary>
    public const string Cannon = "Cannon";
    /// <summary>不可见弹体。 Invisible projectile.</summary>
    public const string Invisible = "Invisible";
    /// <summary>受悬崖、高低差和围墙阻挡的不可见弹体。 Invisible projectile blocked by cliffs, elevation differences and walls.</summary>
    public const string InvisibleLow = "InvisibleLow";
    /// <summary>受高低差影响，但不受悬崖或围墙阻挡的不可见弹体。 Invisible projectile affected by elevation but not blocked by cliffs or walls.</summary>
    public const string InvisibleHigh = "InvisibleHigh";
}

/// <summary>常用原版超级武器的规则名。 Common stock superweapon rules names.</summary>
public static class SuperWeaponNames
{
    /// <summary>核弹攻击。 Nuclear Missile strike.</summary>
    public const string NuclearMissile = "NukeSpecial";
    /// <summary>闪电风暴。 Lightning Storm.</summary>
    public const string LightningStorm = "LightningStormSpecial";
    /// <summary>超时空传送能力。 Chronosphere teleport ability.</summary>
    public const string Chronosphere = "ChronoSphereSpecial";
    /// <summary>铁幕防护能力。 Iron Curtain protection ability.</summary>
    public const string IronCurtain = "IronCurtainSpecial";
    /// <summary>力场护盾。 Force Shield.</summary>
    public const string ForceShield = "ForceShieldSpecial";
    /// <summary>通用伞兵空降能力。 Generic Paradrop ability.</summary>
    public const string Paradrop = "ParaDropSpecial";
    /// <summary>美国专属伞兵空降能力。 America's faction-specific Paradrop ability.</summary>
    public const string AmericanParadrop = "AmericanParaDropSpecial";
    /// <summary>心灵控制超武。 Psychic Dominator superweapon.</summary>
    public const string PsychicDominator = "PsychicDominatorSpecial";
    /// <summary>基因突变超武。 Genetic Mutator superweapon.</summary>
    public const string GeneticMutator = "GeneticConverterSpecial";
    /// <summary>心灵探测揭示区域的能力。 Psychic Reveal area-reveal ability.</summary>
    public const string PsychicReveal = "PsychicRevealSpecial";
    /// <summary>侦察机能力。 Spy Plane reconnaissance ability.</summary>
    public const string SpyPlane = "SpyPlaneSpecial";
}

/// <summary>常用原版动画的规则名。 Common stock animation rules names.</summary>
public static class AnimationNames
{
    /// <summary>轻武器单发弹着特效。 Single-shot small-arms impact effect.</summary>
    public const string BulletImpact = "PIFF";
    /// <summary>晋升老兵时的军衔提示动画。 Veteran promotion indicator animation.</summary>
    public const string Veteran = "VETERAN";
    /// <summary>桥梁爆炸与载具摧毁共用的爆炸动画。 Explosion animation used for bridges and destroyed vehicles.</summary>
    public const string Twlt070 = "TWLT070";
    /// <summary>常用于载具被摧毁时的爆炸动画。 Explosion animation commonly used for destroyed vehicles.</summary>
    public const string SmallBang48 = "S_BANG48";
    /// <summary>循环播放的火焰动画。 Looping fire animation.</summary>
    public const string Fire01 = "FIRE01";
    /// <summary>小型爆炸动画。 Small explosion animation.</summary>
    public const string SmallExplosion = "EXPLOSML";
    /// <summary>中型爆炸动画。 Medium explosion animation.</summary>
    public const string Explosion = "EXPLOMED";
    /// <summary>离子炮命中时使用的环形特效。 Ring effect used for the initial Ion Cannon impact.</summary>
    public const string Ring1 = "RING1";
}

/// <summary>常用原版体素动画的规则名。 Common stock voxel animation rules names.</summary>
public static class VoxelAnimationNames
{
    /// <summary>轮胎体素碎片。 Tire voxel debris.</summary>
    public const string Tire = "TIRE";
    /// <summary>一般体素碎片。 Generic voxel debris fragment.</summary>
    public const string Piece = "PIECE";
    /// <summary>小石块体素碎片。 Pebble voxel debris.</summary>
    public const string Pebble = "PEBBLE";
}

/// <summary>常用原版粒子系统的规则名。 Common stock particle system rules names.</summary>
public static class ParticleSystemNames
{
    /// <summary>火花粒子系统。 Spark particle system.</summary>
    public const string Sparks = "SparkSys";
    /// <summary>喷火粒子系统。 Fire-stream particle system.</summary>
    public const string FireStream = "FireStreamSys";
    /// <summary>气体云粒子系统。 Gas-cloud particle system.</summary>
    public const string GasCloud = "GasCloudSys";
}

/// <summary>原版可选国家和阵营的规则名。 Stock playable country and faction rules names.</summary>
public static class CountryNames
{
    /// <summary>美国（盟军）。 United States (Allied).</summary>
    public const string America = "Americans";
    /// <summary>韩国（盟军）。 South Korea (Allied).</summary>
    public const string Korea = "Alliance";
    /// <summary>法国（盟军）。 France (Allied).</summary>
    public const string France = "French";
    /// <summary>德国（盟军）。 Germany (Allied).</summary>
    public const string Germany = "Germans";
    /// <summary>英国（盟军）。 Great Britain (Allied).</summary>
    public const string GreatBritain = "British";
    /// <summary>利比亚（苏军）。 Libya (Soviet).</summary>
    public const string Libya = "Africans";
    /// <summary>伊拉克（苏军）。 Iraq (Soviet).</summary>
    public const string Iraq = "Arabs";
    /// <summary>古巴（苏军）。 Cuba (Soviet).</summary>
    public const string Cuba = "Confederation";
    /// <summary>俄罗斯（苏军）。 Russia (Soviet).</summary>
    public const string Russia = "Russians";
    /// <summary>尤里阵营。 Yuri's faction.</summary>
    public const string Yuri = "YuriCountry";
}

/// <summary>常用规则 INI 顶层节名。 Common top-level rules INI sections.</summary>
public static class RulesSections
{
    /// <summary>全局游戏规则所在的 INI 节。 INI section for global gameplay settings.</summary>
    public const string General = "General";
}

/// <summary>常用原版规则 INI 键名。 Common stock rules INI keys.</summary>
public static class RulesKeys
{
    /// <summary>装甲类型，用来匹配弹头的伤害倍率。 Armor type used to select the warhead damage multiplier.</summary>
    public const string Armor = "Armor";
    /// <summary>全局生产耗时基准：造价 1000 信用点的项目所需的游戏分钟数。 Global production-time baseline, in game minutes for an item costing 1,000 credits.</summary>
    public const string BuildSpeed = "BuildSpeed";
    /// <summary>建造或训练所需的信用点。 Credit cost to build or train.</summary>
    public const string Cost = "Cost";
    /// <summary>单位或建筑对应的计分点数。 Score value of the unit or building.</summary>
    public const string Points = "Points";
    /// <summary>建筑的净电力；正值供电，负值耗电。 Net building power; positive supplies power and negative consumes it.</summary>
    public const string Power = "Power";
    /// <summary>允许建造或训练前必须满足的前置条件。 Prerequisites that must be met before construction or training.</summary>
    public const string Prerequisite = "Prerequisite";
    /// <summary>主武器的规则名。 Rules name of the primary weapon.</summary>
    public const string Primary = "Primary";
    /// <summary>副武器的规则名。 Rules name of the secondary weapon.</summary>
    public const string Secondary = "Secondary";
    /// <summary>视野半径，以地图格为单位。 Sight radius in map cells.</summary>
    public const string Sight = "Sight";
    /// <summary>单位的基础移动速度。 Base unit movement speed.</summary>
    public const string Speed = "Speed";
    /// <summary>单位或建筑的最大生命值。 Maximum hit points of the unit or building.</summary>
    public const string Strength = "Strength";
}
