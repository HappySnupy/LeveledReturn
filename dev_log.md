# LeveledReturn Dev Log

## 2026-06-30

This entry records the level-up experience, stat point, kill experience, and balance changes adjusted in this pass.

## Level-Up Required Experience

The level-up experience formula was changed to a gentler growth curve than the previous version.

```text
Required experience = 500 + 50 * (current level - 1) + 50 * (current level - 1)^2
```

Implementation:

```csharp
long previousLevels = (long)level - 1L;
long requiredExperience = 500L + (50L * previousLevels) + (50L * previousLevels * previousLevels);
```

Examples:

```text
Lv.1 -> Lv.2: 500
Lv.2 -> Lv.3: 600
Lv.3 -> Lv.4: 800
Lv.4 -> Lv.5: 1100
Lv.5 -> Lv.6: 1500
```

## Level-Up Stat Points

Stat points awarded per level were changed from 1 to 3.

```csharp
public const int StatPointsPerLevel = 3;
```

Both normal experience level-ups and developer level-up item handling use this value.

## Kill Experience Formula

Normal NPC kill experience is calculated from life, damage, and defense.

The life contribution was reduced from the previous `lifeMax / 5`, or `lifeMax * 0.2`, to `lifeMax * 0.15`.

```text
Kill experience = lifeMax * 0.15 + damage + defense * 2
```

Implementation:

```csharp
long lifeExperience = (long)Math.Max(0, experienceLifeMax) * 3L / 20L;
long damageExperience = Math.Max(0, experienceDamage);
long defenseExperience = (long)Math.Max(0, experienceDefense) * 2L;
```

## Boss Experience

Current direction:

```text
First boss kill: 5x base kill experience
Repeat boss kills: no extra first-kill bonus
```

Player-specific defeated boss save data was added through `DefeatedBosses`.

```csharp
private readonly HashSet<string> defeatedBosses = new HashSet<string>();
tag["DefeatedBosses"] = new List<string>(defeatedBosses);
```

Boss keys use `ModNPC.FullName` for modded NPCs and `Terraria:{netID}` for vanilla NPCs.

## Balance Test Notes

Test result:

```text
Killing a boss from Lv.11 0% raised the player to roughly Lv.12 20%.
```

This felt strong enough for a first boss kill reward, but it did not skip multiple levels at once, so it was judged acceptable.

Current balance character:

```text
Fits a casual, fast-growth RPG mod.
May be slightly fast for a slower long-form RPG mod.
```

Recommended additional test ranges:

```text
Three early pre-hardmode bosses
Post-Golem bosses
```

Those ranges should verify whether first-kill level gains and stat point gains push the next boss tier too far.

## 2026-06-30

This pass adjusted overly large boss scaling and player stat bonuses in Calamity, Infernum, and Infernum Master Patch environments, and resolved custom UI layer conflicts.

## NPC Level Scaling

Normal monster and boss health/damage level scaling were separated.

Current normal monster scaling:

```text
Final normal monster life = original life * (1 + level * 0.04)
Final normal monster damage = original damage * (1 + level * 0.015)
```

Current boss scaling:

```text
Final boss life = original life
Final boss damage = original damage * (1 + level * 0.0075)
```

Decisions:

```text
Remove boss life bonus
Reduce boss damage bonus to half of normal monsters
Exclude boss defense bonus
```

In Calamity, Infernum, and Infernum Master Patch combinations, boss health and damage were already heavily amplified. Stacking LeveledReturn scaling directly on top of that made difficulty rise too far.

## Player Stat Bonuses

Stat milestones were changed from every 10 points to every 5 points.

```csharp
public const int MilestoneSize = 5;
```

Vitality and Power bonuses were also increased.

```text
Vitality life per point: +5 -> +7
Power damage per point: +1% -> +2%
Power damage per 5-point milestone: +3% -> +4%
```

UI descriptions were updated to match the real values.

```text
Max life +7, every 5 points: max life +5%
All damage +2%, every 5 points: all damage +4%
```

## Life Force Potion Compatibility

Directly assigning player max life through `statLifeMax` and `statLifeMax2` was removed. The implementation now uses tModLoader's max stat hook, `ModifyMaxStats`.

Previous approach:

```csharp
Player.statLifeMax = MaxLife;
Player.statLifeMax2 = MaxLife;
```

New approach:

```csharp
public override void ModifyMaxStats(out StatModifier health, out StatModifier mana)
{
	base.ModifyMaxStats(out health, out mana);
	health.Base += MaxLife - Player.statLifeMax;
}
```

With this change, the Life Force Potion 20% max life increase applies to the max life after LeveledReturn bonuses, not only vanilla life.

`PostUpdate` tracks max life changes and fills current life only when the max rises while the player was already at full health. This prevents free healing when the player was damaged.

## Custom Resource UI

While adding custom health, mana, and experience bars, removing the vanilla `"Vanilla: Resource Bars"` layer directly caused problems.

Problem:

```text
The vanilla health and mana UI disappeared.
Other UI on the same layer, such as gauges, also disappeared.
```

Fix:

```text
Do not remove the Vanilla: Resource Bars layer.
Insert LeveledReturn custom resource bars before that layer.
Use ModResourceOverlay to hide only vanilla health and mana displays.
```

Added file:

```text
Systems/LeveledResourceOverlay.cs
```

Target final UI state:

```text
Show LeveledReturn custom health, mana, and experience bars.
Hide vanilla heart and mana star displays.
Keep other gauges visible.
Keep the buff bar visible.
```

## Build Check

Each change was checked with `dotnet build`.

Common result:

```text
C# compile and DLL generation: success
.tmod packaging: failed
```

Packaging failure reason:

```text
tModLoader was using LeveledReturn.tmod, so the file could not be opened for writing.
```

Closing tModLoader, or disabling the mod in-game before rebuilding, should allow packaging to finish.

## Hardmode NPC Scaling

Hardmode-specific multipliers were added to NPC level scaling so hardmode enemies get additional life and damage.

The initial direction raised normal enemy damage and boss damage more aggressively, but if the goal is to make stat point investment matter, life should be increased more than damage. Excessive damage makes early hardmode feel abruptly lethal instead of encouraging defensive stat investment.

Final applied values:

```csharp
private const float HardmodeLifeMultiplier = 2.5f;
private const float HardmodeBossLifeMultiplier = 2f;
private const float HardmodeDamageMultiplier = 1.5f;
private const float HardmodeBossDamageMultiplier = 1.35f;
```

Application:

```text
Hardmode normal enemy life: existing level-scaled value * 2.5
Hardmode normal enemy damage: existing level-scaled value * 1.5
Hardmode boss and boss-part life: existing level-scaled value * 2
Hardmode boss and boss-part damage: existing level-scaled value * 1.35
```

Balance intent:

```text
Damage-focused builds can still kill enemies quickly, but long fights are risky.
Defense and life investment should make hardmode combat more stable.
Damage multipliers are lower than life multipliers to avoid excessive instant deaths.
```

Test criteria:

```text
If the player dies after only 2-3 hits from a normal enemy, damage scaling is too high.
If fights are longer but defense/life investment feels stable, the direction is correct.
If damage-focused builds are fast but risky, the result is acceptable.
```

## Build Check

The hardmode NPC scaling change was checked with `dotnet build`.

Result:

```text
C# compile and DLL generation: success
.tmod packaging: failed
```

The packaging failure was again caused by tModLoader holding `LeveledReturn.tmod`.

## 2026-06-30

This pass defined the initial direction for the secondary class system. It organized the Sorcerer secondary classes Archmage and Blood Mage, their core effects, skill slots, UI sizing, and a developer-only reset item.

## Secondary Class Baseline

Secondary classes unlock at level 60.

```text
Secondary class required level: 60
Passive skill slots: up to 3
Active skill slots: up to 1
```

The class-specific core effect granted by each secondary class is treated as a baseline passive that does not consume a passive slot. The 3 passive slots are reserved for separately selectable passive skills added later.

Current Sorcerer secondary class choices:

```text
Archmage
Blood Mage
```

## Archmage

Archmage was defined as a class with much lower max life, mana-based shielding, and stronger mana scaling.

Core effects:

```text
Max life: 50%
Max mana: +20%
Magic damage: +1% per 25 max mana
Mana shield max value: equal to current max mana
```

The mana shield is managed as a separate gauge. In the UI, it occupies the right side of the health gauge as a blue shield segment.

Active skill:

```text
Mana Shield Recharge
Effect: convert current mana 1:1 into shield
Cooldown: 10 seconds
```

The initial cooldown idea was 5 seconds, but that risked making shield cycling too stable, so it was adjusted to 10 seconds.

## Blood Mage

Blood Mage converts mana into a life resource and pays magic weapon costs with health. The direction is a high-risk magic caster.

Core effects:

```text
Max mana: converted into max life
Magic weapon mana cost: replaced with 1.2x life cost
Magic damage: -10%
Incoming damage: 1.4x
Mana regeneration: 3% converted into life regeneration
Magic damage drain: 1% of final magic damage
Drain application: delayed healing over 3 seconds
```

Magic damage drain was designed as delayed healing rather than immediate healing so it would not hard-cap incoming damage. This also makes high-speed weak weapons and slow strong weapons behave more naturally.

Mana regeneration conversion was initially tested at 10%, but actual character mana regeneration can reach about 200 per second, which was too high. It was reduced to 5%, then finalized at 3%.

## Skill Slot Handling

Archmage and Blood Mage core effects were moved into baseline passives.

```text
Archmage baseline effect: does not consume a passive slot
Blood Mage baseline effect: does not consume a passive slot
Archmage active: Mana Shield Recharge
Blood Mage active: none at that point
```

This separates the always-on secondary class identity from the later 3 selectable passive slots.

## Secondary Class UI Adjustment

The skill UI was too small and cramped. Some text overflowed outside buttons.

Adjustment direction:

```text
Increase overall panel size.
Increase button width and height.
Reduce text size slightly.
Remove excessive InventoryBack highlight on button hover.
Apply a cleaner dark-blue button style.
Show selected items with a gold line at the bottom.
```

Hovering a button no longer makes it overly bright; it only slightly brightens the button background.

## Developer Secondary Class Reset Item

A developer-only secondary class reset item was added for testing paths that are not normally accessible in-game.

```text
Item: Developer 2nd Class Reset
Purpose: reset secondary class and skill loadout
Drop: none for now
```

Reset targets:

```text
SecondaryClass
Unlocked skill list
Equipped passive skill list
Equipped active skill
Archmage shield and cooldown state
Blood Mage converted life and delayed healing state
```

## Max Life Flicker Issue

While using Blood Mage, current life repeatedly flickered between 1045 and 1046.

The cause was an early clamp in `ResetEffects()` before final equipment, buff, and class modifiers had all been applied. The Life Force Potion issue was part of the same max life calculation order problem.

Fix direction:

```text
Remove early life clamping from ResetEffects().
Only adjust current life after final max life calculation when necessary.
```

## Build Check Baseline

These changes use the same `dotnet build` baseline as previous changes.

Expected common result:

```text
C# compile and DLL generation: success
.tmod packaging may fail
```

The `.tmod` packaging failure is treated as a file lock issue when tModLoader is using `LeveledReturn.tmod`, separate from C# compilation success.

## Blood Mage Drain Rebalance

Blood Mage magic drain was adjusted again to use final magic damage as its basis.

Adjustment history:

```text
Initial value: 1% of final magic damage
First adjustment: 3% of final magic damage
Second adjustment: 2% of final magic damage
Final adjustment: 1.5% of final magic damage
```

Final applied value:

```csharp
public const float BloodMageLifeStealRatio = 0.015f;
```

Current drain behavior:

```text
Condition: Blood Mage + magic damage + actual damage >= 1 + exclude target dummies
Healing: final damage * 0.015
Healing method: delayed over 3 seconds, 180 ticks
```

Examples:

```text
Final magic damage 100  -> 1.5 total healing
Final magic damage 500  -> 7.5 total healing
Final magic damage 1000 -> 15 total healing
```

UI description was updated to match:

```text
Base drain: heal 1.5% magic damage over 3 seconds
```

Changed files:

```text
ModPlayers/LeveledPlayer.cs
Systems/LeveledUISystem.cs
```

After the final 1.5% adjustment, a separate build was not rerun. At the previous 3% adjustment point, C# compilation and DLL generation succeeded, while `.tmod` packaging failed because tModLoader was holding `LeveledReturn.tmod`.

## 2026-06-30

This pass expanded secondary class combat concepts overall. It implemented and organized Warrior, Ranger, Summoner, and Rogue secondary class names, core passives, active skills, and combat UI display.

## Warrior Secondary Classes

Warrior was split into the aggressive Berserker and defensive Guardian.

Current Warrior secondary classes:

```text
Berserker
Guardian
```

Names previously considered included tanker and templar. The final defensive name became `Guardian`. For old save compatibility, previous skill IDs `templar.base` and `templar.shield` are normalized to `guardian.base` and `guardian.shield`.

## Berserker

Berserker is a melee class that gets stronger by staying close and fighting aggressively, with drain as a close-combat dealer.

Core effects:

```text
Max life: +25%
Melee damage: +15%
Melee attack speed: +15%
Incoming damage: +20%
```

Blood Rage:

```text
Max value: 100
Normal enemy melee hit: +5
Boss or boss-part melee hit: +8
At max stacks: melee damage +25%
At max stacks: melee attack speed +20%
At max stacks: movement speed +50%
Decay delay: 5 seconds
Decay speed: 0.5 per tick
```

Close-quarters bonus:

```text
Within 120px: melee damage +15%
120px to 300px: scales down by distance
300px or farther: no bonus
```

Drain:

```text
Base drain: 1% of melee damage dealt
Blood Rage max bonus drain: +2%
Blood Pact max power bonus drain: +5%
No hard cap on drain
```

Active skill:

```text
Blood Pact
Effect: spend up to half current life, gaining damage, speed, and drain bonuses based on spent ratio
Max bonus reference: spending 50% max life
Max damage bonus: +25%
Max attack speed bonus: +20%
Max drain bonus: +5%
Duration: 10 seconds
Cooldown: 30 seconds
```

UI:

```text
Show Blood Rage gauge below the health bar.
Show close-range bonus radius around the player as a dotted circle.
```

## Guardian

Guardian was defined as a party tank that survives by lowering damage and using high life, defense, and shields.

Core effects:

```text
Max life: +50%
Defense: +25%
Damage dealt: -25%
```

Active skill:

```text
Guardian Shield
Shield amount: 500% of current defense
Duration: 30 seconds
Cooldown: 45 seconds
Incoming damage while shield is active: -20%
Life regeneration while shield is active: defense / 6
```

UI:

```text
Show a shield gauge below the health bar.
If no shield exists and the skill is cooling down, show remaining cooldown.
```

## Ranger Secondary Classes

Ranger was split into the fast sustained-fire `Shooting Star` and the slower precision `Marksman`.

Current Ranger secondary classes:

```text
Shooting Star
Marksman
```

Previously considered names such as Gunslinger and Hunter were not used. Old `gunner` and `hunter` skill IDs are normalized to the final names.

## Marksman

Marksman is a precision ranged class centered on critical damage, long-range bonuses, and mark detonation.

Core effects:

```text
Critical chance: +10%
Critical damage: +20%
Every 1% critical chance above 100%: critical damage +1%
```

Distance bonus:

```text
400px or closer: no extra damage
400px to 900px: scales up by distance
900px or farther: ranged damage +15%
```

Marks:

```text
Direct ranged hit applies 1 mark.
Mark duration: 10 seconds
Max marks: 5
At 5 marks: detonate
Detonation damage: 20% of accumulated ranged damage dealt while marking
```

Active skill:

```text
Evade
Effect: 2 seconds of hit immunity
Cooldown: 30 seconds
After a successful evade: ranged damage +10% for 5 seconds
Character opacity while evading: 30%
```

UI:

```text
Show Marksman distance bonus start and max ranges as dotted circles.
Show marks with vanilla wooden arrow icons below the NPC health area.
```

## Shooting Star

Shooting Star is a high-speed ranged class using attack speed, mobility, and periodic extra projectiles.

Core effects:

```text
Ranged damage: -10%
Ranged attack speed: +30%
Movement speed: +10%
Every 1% critical chance above 100%: attack speed +1%
Excess critical attack speed bonus cap: +15%
```

Extra projectile:

```text
Every 5 ranged hits, fire a falling star projectile.
Falling star damage: 30% of the triggering hit damage
Hit counter retention time: 15 seconds
Apply a 1-tick delay so the same attack does not overcount.
```

Active skill:

```text
Star Dash
Effect: horizontal dash in the aim direction
Base cooldown: 10 seconds
Each ranged hit reduces cooldown by 1 second
Cooldown reduction internal delay: 1 second
```

This caps practical cooldown reduction at about 5 seconds during continuous attacks, so the real cooldown does not drop below about 5 seconds.

UI:

```text
Show remaining ranged hits until the next falling star with bullet icons.
```

## Summoner Secondary Classes

Summoner was split into `Swarm Lord`, using many summons, and `Punisher`, using whip commands. The previous Whipmaster naming was changed to Punisher to avoid being too narrowly whip-focused, and the active skill was renamed from `Execution Order` to `Punishment`.

Current Summoner secondary classes:

```text
Swarm Lord
Punisher
```

## Swarm Lord

Swarm Lord is a persistent summoner that increases minion slots and regains damage based on used slots.

Core effects:

```text
Max minion slots: +2
Summon damage: -15%
Summon damage per used minion slot: +2%
Slot-based damage bonus cap: +24%
Movement speed: +10%
```

Active skill:

```text
Hive Mind
Effect: summon damage +20% for 8 seconds
When a summon attack hits, deal 20% splash damage to nearby enemies.
Splash radius: 160px
Cooldown: 30 seconds
```

## Punisher

Punisher marks targets with whips and makes summons focus the marked target more aggressively.

Core effects:

```text
Summon damage: +10%
Whip damage: +15%
Whip attack speed: +20%
Whip range: +15%
```

Whip mark:

```text
Direct whip hit applies a mark.
Mark duration: 6 seconds
Summon damage against marked target: +15%
```

Active skill:

```text
Punishment
Effect: focus summons on the target for 6 seconds
Damage bonus: +20%
Additional critical chance: +15%
Cooldown: 25 seconds
Target priority: cursor-near enemy first; otherwise last whip-marked target
```

If the target dies or disappears, the effect transfers to a nearby enemy.

## Rogue Secondary Classes

Rogue prioritizes Calamity's Rogue DamageClass when available and falls back to a generic damage class otherwise. Rogue secondary classes were defined as the fast mana-burning `Wraith` and the poison-stacking `Venomancer`.

Current Rogue secondary classes:

```text
Wraith
Venomancer
```

## Wraith

Wraith sacrifices health for mobility, projectile speed, and temporary mana-based empowered attacks.

Core effects:

```text
Max life: 70%
Movement speed: +20%
Rogue projectile speed: +15%
Max mana: +10%
```

Active skill:

```text
Mana Infusion
Charges: 5
Duration: 15 seconds
Cooldown: 45 seconds
Each empowered attack spends 20% of current mana.
Each mana spent increases final damage by 0.1%.
Drain based on max power: up to 10% of rogue damage.
```

Attack IDs are tracked so multiple projectiles from one empowered attack do not consume the effect multiple times.

## Venomancer

Venomancer sacrifices direct damage and uses Toxin buildup, detonation, and transfer.

Core effects:

```text
Direct rogue damage: -20%
Calamity stealth regeneration: +15%
Rogue hits apply Toxin
Toxin application internal cooldown: 15 ticks
```

Toxin:

```text
Duration: 5 seconds
Damage interval: 0.5 seconds
Total stack damage: 20% of the triggering hit damage
Max stacks: 5
On target death, transfer 50% of remaining Toxin to the nearest enemy within 240px
```

Active skill:

```text
Venom Pulse
Effect: emit an expanding pulse centered on the player
Maximum radius: 480px
Consume Toxin on enemies touched by the pulse
Immediate damage: 110% of remaining Toxin damage
Cooldown: 30 seconds
```

UI:

```text
Show Toxin stacks above NPCs with a vanilla venom flask icon.
Show Mana Infusion charges above the player with icons.
```

## Stealth Strike And Near-Miss Evasion Review

For Calamity Rogue stealth strikes, the appropriate direction is to read the stealth strike flag recorded on the actual fired projectile, not the player's current stealth value.

Review direction:

```text
If directly referencing Calamity is acceptable, use projectile.Calamity().stealthStrike.
If weak compatibility must be kept, use a separate compatibility class or reflection.
Checking only the player's current stealth can be inconsistent after projectile creation.
```

For near-miss projectile detection, hostile projectiles should be checked using their old position to current center segment, not only current position.

Recommended determination:

```text
Only check hostile projectiles.
Calculate distance from oldPosition -> Center segment.
Do not count projectiles that actually collide with the player as near misses.
Trigger only once per projectile.
Special handling is needed for lasers, large AoE, and collision-specific projectiles.
```

This determination can later support rogue evasion/counter passive or active skills.

## Main Modified Files

Main files changed for the secondary class implementation:

```text
ModPlayers/LeveledPlayer.cs
Systems/LeveledUISystem.cs
Skills/LeveledSkillRegistry.cs
Globals/LeveledGlobalNPC.cs
Globals/LeveledGlobalProjectile.cs
Projectiles/ShootingStarMeteorProjectile.cs
Projectiles/VenomPulseProjectile.cs
Localization/en-US_Mods.LeveledReturn.hjson
Localization/ko-KR_Mods.LeveledReturn.hjson
```

## Build Check

Before finishing the secondary class implementation, a compile-only check was used to avoid the packaging file lock issue.

```text
dotnet msbuild -t:Compile -p:BuildMod=true
```

Result:

```text
C# compile: success
```

The later `dev_log.md` document cleanup was not a code change, so no separate build was run for it.

## 2026-06-30

This pass implemented the two Rogue secondary classes in more detail. `Wraith` spends mana for short empowered attacks and drain, while `Venomancer` reduces direct damage in exchange for Toxin buildup and burst recovery.

## Wraith

Wraith was defined around lower max life, higher mobility, faster projectiles, and mana-based empowered attacks.

Core effects:

```text
Max life: -30%
Movement speed: +20%
Rogue projectile speed: +15%
Max mana: +10%
```

Active skill:

```text
Mana Infusion
Cooldown: 45 seconds
Empowers the next 5 rogue attacks
Each empowered attack spends 20% current mana
Damage formula: base damage * (1 + spent mana * 0.001)
Drain: input damage based, stronger when more mana is spent
```

The skill was changed from spending 20% max mana to spending 20% current mana. This makes the first attack strongest when mana is high and creates natural diminishing power afterward.

Drain scaling also reflects spent mana. Because the skill already has a long cooldown and only 5 charges, no additional hard cap was added at this stage.

Visual effect:

```text
Show 5 mana stars above the player's head after using Mana Infusion.
Remove 1 star each time an empowered attack is consumed.
The player can directly see remaining empowered attacks during combat.
```

## Venomancer

Venomancer reduces direct damage and recovers value through Toxin stacking and Venom Pulse.

Core effects:

```text
Direct rogue damage: -20%
Calamity stealth regeneration speed: +15%
Rogue hits apply Toxin
```

Toxin:

```text
Apply 20% of hit damage as damage over 5 seconds.
Maximum 5 stacks per target.
No critical hits.
Calculated per owner.
On death, transfer 50% of remaining damage to a nearby target.
```

Toxin transfer goes to the nearest single enemy within 240px, not evenly to all nearby enemies. This avoids spreading damage too widely while still making poison naturally jump to the next target.

Active skill:

```text
Venom Pulse
Cooldown: 30 seconds
Emit a circular pulse from the player.
Consume Toxin stacks on touched enemies.
Immediate damage: 110% of remaining Toxin damage.
```

Toxin is stored on each target NPC and tracked by player. Toxin damage and Venom Pulse damage are direct strikes based on actual remaining damage, so defense does not repeatedly over-reduce the same poison damage.

## Calamity Rogue Compatibility

The Rogue line uses Calamity's Rogue DamageClass when available, and falls back to a generic/throwing-style class otherwise.

Venomancer stealth regeneration is applied through reflection instead of a direct Calamity compile reference.

```text
Target CalamityPlayer fields:
stealthGenStandstill
stealthGenMoving
```

This keeps the mod loadable even when Calamity is not installed.

## Temporary Inspection Tool Error

During the process of checking internal Calamity fields, a temporary inspection program `inspect.exe` threw a .NET exception popup.

```text
inspect.exe - Application error
Unknown software exception (0xe0434352)
```

This came from the temporary inspection utility, not from the mod runtime file. The temporary inspection project was removed afterward. The final mod build and implementation state were not affected.

## Multiplayer Review Direction

For multiplayer stability, the next checks should happen in this order:

```text
1. Player progression sync
   - level, experience, stats, primary/secondary class, equipped active skill

2. Active skill request structure
   - client requests skill use from server
   - server validates cooldown and conditions
   - server applies effects and broadcasts required state

3. Server authority for combat states
   - Wraith empowered attack mana spending
   - Venomancer Toxin apply / DoT / transfer
   - Venom Pulse damage handling

4. Separate visual effects from real damage
   - damage, healing, and state changes should be server-side
   - stars, icons, pulse visuals can be client-side

5. Test environment
   - prefer dedicated server + two clients over Host & Play
```

The major risk is client and server both applying the same additional damage. Toxin DoT and Venom Pulse should be locked to server-only processing.

## Main Modified Files

Files mainly involved in the Rogue secondary class implementation and review:

```text
ModPlayers/LeveledPlayer.cs
Globals/LeveledGlobalNPC.cs
Systems/LeveledUISystem.cs
Skills/LeveledSkillRegistry.cs
Projectiles/VenomPulseProjectile.cs
build.txt
```

## Build Check

After implementing the Rogue secondary classes, `dotnet build` was used.

```text
dotnet build
```

Result:

```text
C# compile: success
.tmod packaging: success
Warnings: 0
Errors: 0
```

## 2026-06-30

This pass focused on multiplayer stability: experience distribution, boss experience progression state sync, UI localization, and tooltip display.

## Multiplayer Review Priority

Priority order for multiplayer:

```text
1. Player progression sync
   - level, experience, stat points, stats
   - primary and secondary class state
   - equipped active skill

2. Experience payout authority
   - NPC kill experience is calculated on the server
   - clients must not duplicate experience payouts

3. Combat state sync
   - Marksman marks
   - Wraith empowered attacks
   - Venomancer Toxin and Venom Pulse

4. Separate UI from real state
   - UI displays current state
   - real level, experience, class, and skill state are based on synced data
```

The actual two-player test could not be performed immediately, so code-verifiable portions were handled first and real connection testing was left for later.

## Normal Monster Experience Distribution

Normal monster kill experience is shared with nearby players on the same team.

The range is based on Terraria's ordinary multiplayer team behavior and gem-like nearby sharing.

Decision:

```text
Same team as the killer
Within 200 tiles
Share normal monster experience
```

The 200-tile range can include nearby players just off-screen, but avoids behaving like global sharing across the whole map.

## Boss Experience Distribution

Because bosses gain health in multiplayer, paying the old multiplier directly could overpay experience.

Boss experience was adjusted to pay only 20% of base kill experience for repeat kills.

```text
Boss experience = base kill experience * 0.2
```

First-kill tracking is still per player, but the actual paid amount was reduced to avoid overpayment from boss health scaling.

## Marksman Mark Verification

Marksman marks were checked to ensure that at 5 stacks the detonation effect fires and the mark count resets afterward.

Check flow:

```text
Accumulate marks.
Reach 5 stacks.
Trigger extra damage.
Reset mark stacks.
```

This matches the intended build-up and detonation loop.

## Secondary Class Tooltip Direction

Previously, hovering secondary class buttons showed stat-heavy descriptions. The tooltip direction was changed to quick role explanations so players can immediately understand what each class does.

Example direction:

```text
Guardian: A warrior specialized in defense and survival.
Berserker: A warrior who spends life to attack harder.
Marksman: A long-range dealer that stacks marks for powerful shots.
Shooting Star: A fast ranged dealer using stars and mobility.
Swarm Lord: A summoner who strengthens many summons steadily.
Punisher: A summoner who combines direct whip combat with summon support.
Wraith: A rogue who spends life and mana to empower attacks.
Venomancer: A rogue who stacks poison and detonates it.
```

Specific numerical values were removed from class selection tooltips where they made the description too dense.

## English/Korean Localization

The UI and skill descriptions were moved into English and Korean localization files.

Applied scope:

```text
Stat names
Class names
Primary and secondary class descriptions
Stat bonus descriptions
Passive skill names and descriptions
Active skill names and descriptions
UI buttons and guide text
Inactive item guide text
```

Skill definitions now display localization keys instead of hard-coded strings.

```text
Mods.LeveledReturn.Skills.{Key}.DisplayName
Mods.LeveledReturn.Skills.{Key}.Description
Mods.LeveledReturn.UI.{Key}
```

Main localization files:

```text
Localization/en-US_Mods.LeveledReturn.hjson
Localization/ko-KR_Mods.LeveledReturn.hjson
```

## Tooltip Background Handling

Tooltips shown on hover received a custom background because plain text was hard to read.

Display method:

```text
Dark translucent background
Gold border
Automatic line wrapping
Draw near the mouse position
Clamp position so it does not leave the screen
```

Applied targets:

```text
Primary class buttons
Secondary class buttons
Stat +/- buttons
Passive skill buttons
Active skill buttons
Class confirm/cancel buttons
```

Instead of calling `Main.instance.MouseText(...)` directly, tooltip text is stored in the UI system and drawn with a background at the end of panel rendering.

## Main Modified Files

Files mainly changed for multiplayer, UI, and localization cleanup:

```text
Globals/LeveledGlobalNPC.cs
ModPlayers/LeveledPlayer.cs
Systems/LeveledUISystem.cs
Skills/LeveledSkillRegistry.cs
Globals/LeveledGlobalItem.cs
Localization/en-US_Mods.LeveledReturn.hjson
Localization/ko-KR_Mods.LeveledReturn.hjson
```

## Build Check

After the final tooltip background and localization cleanup, the code was checked with `dotnet build --no-restore`.

```text
dotnet build --no-restore
```

Result:

```text
C# compile: success
Warnings: 0
Errors: 0
```

## 2026-06-30

This pass organized common secondary-class baseline ability handling, combat tuning for some classes, visual effects, and UI display issues. Wraith Mana Infusion drain was fixed at a 10% maximum, and Shooting Star meteor homing was implemented as mild guidance.

## Common Base Ability Handling

Class-unique always-on abilities for secondary classes were separated from selectable passive slots and treated as base abilities.

Application direction:

```text
Add LeveledSkillType.Base.
Change each secondary class base skill from Passive to Base.
Show base ability in its own read-only area in the skill UI.
Only actually selected passives are shown in passive slots.
Exclude old saved base passives from the passive list.
```

Class base ability descriptions were kept separate from active skill descriptions. Base ability text explains the class's always-on combat direction, while active skill text describes Blood Pact, Star Dash, Evade, Hive Mind, Punishment, Mana Infusion, Venom Pulse, and similar effects.

## Berserker Adjustment

Berserker Blood Rage accumulation was restricted to direct melee hit logic at first.

Problems found:

```text
Some non-direct projectile-like melee attacks were classified as melee and built Blood Rage.
The range display could draw huge rays across the whole screen for some long melee effects.
```

Changes:

```text
Only item direct attacks were treated as true melee.
Only true melee attacks built Blood Rage.
Projectile-based non-direct attacks were excluded from Blood Rage.
Movement speed now scales with Blood Rage percent.
Maximum movement speed bonus: +50%.
```

The melee range display was changed from a subdivided rotating ray style to small angular markers around the player. This avoids drawing large red rays across the full screen.

## Shooting Star Adjustment

Mild homing was added to falling star projectiles.

Current values:

```text
Targeting relation: hostile NPCs
Homing search range: 480px
Homing strength: 0.06
Preserve speed magnitude and adjust only direction strongly.
```

Homing uses the nearest chaseable NPC. The target is not strong full tracking; it slightly corrects near-miss projectiles.

## Marksman Visual Effect

Evade now has a clearer visual indication when it successfully grants the empowered state.

Applied effects:

```text
Change player tint while empowered.
Add gold lighting.
Spawn GoldFlame dust periodically.
```

## Swarm Lord / Punisher Visual Effects

Visual effects were added so active skill duration is clear during combat.

Swarm Lord:

```text
Green tint while Hive Mind is active.
Green lighting.
Keep existing spore dust effect.
```

Punisher:

```text
Red tint while Punishment is active.
Red lighting.
Blood dust around the player.
Keep existing target marker dust.
```

## Wraith Adjustment

Mana Infusion UI and spending logic were refined.

UI change:

```text
Remove background behind remaining Mana Infusion attack stars.
Show only star icons above the player.
```

Spending change:

```text
If one attack spawns multiple projectiles, Mana Infusion spends only once.
Projectiles created by the same attack share an attack ID.
The same attack ID cannot consume Mana Infusion multiple times.
Server hit reports also include attackId.
```

Drain ratio was adjusted to the final player-facing value:

```text
Mana Infusion max drain: 5% -> 10%
```

The drain ratio scales by how close the actual mana spent is to the intended mana cost and can reach 10%.

## Venomancer Toxin Display

Toxin stack UI was added so Venomancer can see poison state around targets.

Display method:

```text
Show only for the local player when they are Venomancer.
Show vanilla Flask of Venom icons above NPCs affected by Toxin.
Show as many icons as current stack count.
Reduce opacity as remaining time gets short.
```

NPC Toxin state is synced for multiplayer display.

Synced data:

```text
Player index
Toxin stack count
Remaining damage per stack
Remaining duration per stack
```

Adding, consuming, expiring, or transferring Toxin sets NPC netUpdate.

## Main Modified Files

Files mainly changed in this pass:

```text
Skills/LeveledSkillRegistry.cs
ModPlayers/LeveledPlayer.cs
Systems/LeveledUISystem.cs
Globals/LeveledGlobalNPC.cs
Globals/LeveledGlobalProjectile.cs
Projectiles/ShootingStarMeteorProjectile.cs
Localization/en-US_Mods.LeveledReturn.hjson
Localization/ko-KR_Mods.LeveledReturn.hjson
```

## Build Check

Immediately after the code change, `dotnet build --no-restore` succeeded for C# compile with zero warnings and zero errors.

```text
dotnet build --no-restore
```

Immediate result:

```text
C# compile: success
Warnings: 0
Errors: 0
```

During later document cleanup, a build reached DLL generation but failed at `.tmod` packaging.

```text
C# DLL generation: success
.tmod packaging: failed
```

Failure reason:

```text
tModLoader was using LeveledReturn.tmod, so the package file could not be opened.
```

Closing tModLoader or disabling the mod in-game before rebuilding should allow packaging to proceed.

## 2026-06-30

This pass adjusted secondary class combat feel, range displays, active skill UI, empowered visual effects, and some cooldown/stack limits.

## Range Display And UI Layer

Berserker and Marksman combat bonus ranges are now displayed in the game world.

```text
Berserker inner circle: 120px
Berserker outer circle: 300px
Marksman inner circle: MarksmanDistanceBonusStart
Marksman outer circle: MarksmanDistanceBonusEnd
```

The range circles previously appeared above inventory, minimap, and health UI. The range layer was moved to the bottom through `ModifyInterfaceLayers`.

## Active Skill Icon And Cooldown Display

The active skill icon was moved to the right side of the experience bar.

Icon texture loading and frame handling were reinforced so animated or unloaded item icons do not render incorrectly.

```text
Main.instance.LoadItem(itemId)
TextureAssets.Item[itemId]
Main.itemAnimations[itemId]?.GetFrame(icon) ?? icon.Frame()
```

Cooldown overlay is now only drawn when both remaining cooldown and total cooldown are greater than zero.

## Archmage Adjustment

Mana Shield Recharge cooldown was increased to 30 seconds.

```csharp
public const int ArchmageShieldRechargeCooldownTicks = 1800;
```

## Berserker Adjustment

Blood Rage accumulation was changed from a strict true-melee check to a broader melee-damage hit with internal cooldown.

```text
Condition: hit with DamageClass.Melee damage
True melee restriction: removed
Blood Rage stack internal cooldown: 15 ticks
Blood Rage decay delay: 300 ticks
```

Blood Rage drain uses base drain plus empowered drain.

```text
Base drain: 1% of melee damage
Blood Rage 100% additional drain: +2%
Blood Pact max power additional drain: +5%
Maximum drain: 8%
```

Blood Pact was given stronger visual effects: red dust burst, red lighting, stronger player tint, and fullBright.

## Marksman Adjustment

Marksman distance bonus ranges are displayed on screen like Berserker ranges.

After Evade succeeds, the empowered state now shows more clearly through GoldFlame dust burst, gold lighting, stronger player tint, and fullBright.

## Shooting Star Adjustment

The falling star projectile now fixes `tileCollide = false` in `AI()` so terrain does not block it.

A 5-hit warning UI was added.

```text
Display position: above the player
Display icon: Musket Ball
Display count: current meteor counter, 1 to 4 icons
When 4 icons are shown, the next valid attack triggers the meteor.
```

The hit counter now expires if it is not consumed or refreshed for 15 seconds.

```csharp
public const int ShootingStarMeteorHitExpireTicks = 900;
```

The Musket Ball and star icons no longer use dark background boxes, and icon size was reduced to 16px.

## Wraith Adjustment

The missing Mana Infusion empowered attack indicator was fixed.

```text
Display position: above the player's head
Display icon: Mana Crystal
Display count: ManaInfusionCharges
Icon size: 16px
Background: none
Texture loading: Main.instance.LoadItem(ItemID.ManaCrystal)
```

## Venomancer Adjustment

Multi-projectile weapons could apply multiple Toxin stacks in the same instant, so Toxin application received its own internal cooldown.

```csharp
public const int VenomancerToxinApplyCooldownTicks = 15;
```

```text
Venomancer + Rogue damage + valid target + Toxin cooldown <= 0
=> apply 1 Toxin stack
=> block additional Toxin application for 15 ticks
```

## Swarm Lord / Punisher Visual Effect Reinforcement

Swarm Lord and Punisher empowered effects were made more visible during combat.

```text
Swarm Lord: stronger green lighting during Hive Mind, more JungleSpore dust, fullBright
Punisher: stronger red lighting during Punishment, more Blood dust, fullBright
```

Common dust generation was moved into `SpawnPlayerEmpowerDust`, which emits dust outward from the player center.

## Main Modified Files

```text
ModPlayers/LeveledPlayer.cs
Systems/LeveledUISystem.cs
Globals/LeveledGlobalProjectile.cs
Projectiles/ShootingStarMeteorProjectile.cs
```

## Build Check

Main changes were checked with `dotnet build`.

```text
C# compile and DLL generation: success
.tmod packaging: failed
```

The packaging failure was caused by the running tModLoader process holding `tModLoader/Mods/LeveledReturn.tmod`.

## 2026-06-30

This entry rechecked the current published code state and records the actual build result.

## Publishing Metadata

Current publishing information from `build.txt`:

```text
displayName = TerraStory
author = HappySnupy
version = 0.1
weakReferences = CalamityMod
```

The internal namespace and code name still use `LeveledReturn`; only the Workshop/display name is published as TerraStory.

## NPC Levels And Experience

NPC levels are rolled from nearby player levels.

```text
Normal NPC reference player search range: 200 tiles
Level offset: reference level -3 to +2
Minimum level: 1
Boss/boss parts: highest level among all active players
```

Boss parts and same-type boss NPCs share an already applied level, preventing multi-part bosses from having inconsistent levels per segment.

Current NPC scaling:

```text
Normal NPC life: +2.5% per level
Normal NPC damage: +1.5% per level
Normal NPC defense: level / 4 added
Hardmode normal NPC life: additional 1.5x
Hardmode normal NPC damage: additional 1.25x
Boss life: +0.5% per level
Boss damage: no additional modifier
Calamity Aquatic Scourge family: excluded from stat scaling
```

Experience is calculated from original NPC stats, not level-scaled stats.

```text
Kill experience = original lifeMax * 0.15 + original damage + original defense * 2
First boss kill: 5x base experience
Repeat boss kill: 20% of base experience
Normal NPC team experience share range: 200 tiles
```

Boss experience is paid to team members who interacted with the boss. Normal NPC experience is shared with nearby living players on the same team.

## Class And Skill Structure

The current class structure is 5 primary classes and 10 secondary classes.

```text
Primary class required level: 30
Secondary class required level: 60
Equipped passive slots: 3
Equipped active slots: 1
Active skill key: O
Stats panel toggle key: P
```

Each secondary class base ability is separated as `LeveledSkillType.Base` and does not occupy a passive slot. The actual selectable skill is centered on the active skill.

```text
Guardian: Guardian Shield
Berserker: Blood Pact
Archmage: Mana Shield Recharge
Blood Mage: Blood Stasis
Shooting Star: Star Dash
Marksman: Evade
Swarm Lord: Hive Mind
Punisher: Punishment
Wraith: Mana Infusion
Venomancer: Venom Pulse
```

## Secondary Class Balance Baseline

Current major published values:

```text
Guardian: max life +50%, defense +25%, damage dealt 0.75x
Guardian Shield: defense * 5 shield, 30s duration, 45s cooldown, incoming damage -20%
Berserker: max life +25%, melee damage +15%, melee speed +15%, incoming damage +20%
Blood Rage: max 100, normal +5, boss +8, decays after 5s at 30 per second
Blood Pact: 10s duration, 30s cooldown, spending 50% max life gives damage +25%, speed +20%, drain +5%
Archmage: max life 50%, max mana +20%, magic damage +1% per 25 max mana
Blood Mage: magic damage 0.9x, incoming damage 1.5x, mana costs replaced with 1.2x life cost
Blood Mage drain: heals 1.5% of magic damage over 3s
Shooting Star: ranged damage 0.9x, ranged speed +30%, movement speed +10%, every 5th hit creates a meteor for 30% previous damage
Marksman: ranged crit +10%, crit damage +20%, distance bonus up to +15% damage, mark explosion 20%
Swarm Lord: minion slots +2, summon damage -15%, +2% damage per used slot, max +24%
Punisher: summon damage +10%, whip damage +15%, whip speed +20%, whip range +15%
Wraith: max life 70%, movement speed +20%, projectile speed +15%, max mana +10%
Mana Infusion: 5 charges, 15s duration, 45s cooldown, spends 20% current mana, max drain 10%
Venomancer: direct damage 0.8x, stealth recovery 1.15x, Toxin deals 20% damage over 5s, max 5 stacks
Venom Pulse: immediate damage for 110% of remaining Toxin damage, 30s cooldown
```

## UI And Combat Display

Custom resource UI is inserted before the vanilla resource bar layer.

```text
Health bar
Mana bar
Experience bar
Equipped active skill icon and cooldown overlay
Sorcerer missing-mana damage bonus gauge
Warrior drain cooldown gauge
Guardian shield gauge
Berserker Blood Rage gauge
Archmage split health/mana-shield bar
Blood Mage blood-casting state bar
```

Combat display layers are drawn in world coordinates.

```text
Berserker close-range bonus radius
Marksman distance bonus radius
Marksman mark stacks
Shooting Star meteor counter
Wraith Mana Infusion charges
Venomancer Toxin stacks
```

The stats/class panel opens with `P`, and resource bars can be repositioned by dragging them with the mouse.

## Multiplayer Sync

Progression state and combat state are separated into different packets.

```text
Progression state: level, experience, stat points, stats, primary/secondary class, unlocked/equipped skills, defeated boss records
Combat state: shield, Blood Rage, active cooldowns, marks, charges, poison state, etc.
Request packets: spend stats, advance class, toggle passive, equip active, use active
Report packets: NPC hit, projectile hit, absorption state, Evade trigger
```

Combat determinations that may originate from the client are reported to the server. The server finalizes Toxin, Mana Infusion, Blood Rage, and Marksman/Shooting Star effects. Packet parsing catches `IOException` and ignores malformed packets.

## Localization

UI text, class names, class descriptions, skill names, and skill descriptions are split into English and Korean hjson files.

```text
Localization/en-US_Mods.LeveledReturn.hjson
Localization/ko-KR_Mods.LeveledReturn.hjson
```

Skill text uses this key structure:

```text
Mods.LeveledReturn.Skills.{Key}.DisplayName
Mods.LeveledReturn.Skills.{Key}.Description
Mods.LeveledReturn.UI.{Key}
```

## Build Check

The current code was checked with `dotnet build --no-restore`.

```text
dotnet build --no-restore
```

Result:

```text
C# DLL generation: success
.tmod packaging: failed
Warning: Image loading failed: unknown image type
Error: TML003
```

Packaging failure reason:

```text
tModLoader is using C:\Users\HappySnupy\OneDrive\Documents\My Games\Terraria\tModLoader\Mods\LeveledReturn.tmod, so the new .tmod file cannot be created.
```

C# compilation and DLL generation passed, so the current failure is treated as a running tModLoader file lock issue rather than a source compile error. Closing tModLoader or disabling the mod in-game before rebuilding should allow packaging to proceed.
