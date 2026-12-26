// Isolated acceptance checks. The production combat modules are compiled alongside these minimal Unity doubles.
// Run with verify_combat.ps1 from the repository; full scene and UI checks still require Unity Play Mode.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using HexCombat;
namespace UnityEngine
{
    public class MonoBehaviour { }
    public class ScriptableObject
    {
        public string name;
        public static T CreateInstance<T>() where T : new() => new T();
    }
    public class CreateAssetMenuAttribute : Attribute { public string menuName, fileName; }
    public class TextAreaAttribute : Attribute { }
    public class GameObject { public T AddComponent<T>() where T : new() => new T(); }
    public struct Color
    {
        public Color(float r, float g, float b, float a = 1) { }
        public static Color white => new Color();
        public static Color gray => new Color();
    }
    public static class Mathf
    {
        public static int Max(params int[] values) => values.Max();
        public static int Abs(int a) => Math.Abs(a);
        public static int Clamp(int x, int a, int b) => Math.Clamp(x, a, b);
    }
    public struct Vector3Int
    {
        public int x, y, z;
        public Vector3Int(int x, int y, int z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }
        public static Vector3Int operator +(Vector3Int a, Vector3Int b) => new Vector3Int(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3Int operator -(Vector3Int a, Vector3Int b) => new Vector3Int(a.x - b.x, a.y - b.y, a.z - b.z);
        public static bool operator ==(Vector3Int a, Vector3Int b) => a.Equals(b);
        public static bool operator !=(Vector3Int a, Vector3Int b) => !a.Equals(b);
        public override bool Equals(object b) => b is Vector3Int v && v.x == x && v.y == y && v.z == z;
        public override int GetHashCode() => HashCode.Combine(x, y, z);
    }
    public class TextAsset { public string text; }
    public static class JsonUtility { public static T FromJson<T>(string s) => System.Text.Json.JsonSerializer.Deserialize<T>(s, new System.Text.Json.JsonSerializerOptions { IncludeFields = true }); }
    public static class Debug { public static void LogError(string s) => throw new Exception(s); }
    public static class Resources
    {
        public static List<ScriptableObject> Assets = new List<ScriptableObject>();
        public static T[] LoadAll<T>(string s) => Assets.OfType<T>().ToArray();
        public static T Load<T>(string name) where T : class => new TextAsset { text = File.ReadAllText("Assets/A_Code/Resources/" + name + ".json") } as T;
    }
}
public class HexTile
{
    public Vector3Int position;
    public BoardZone zone;
}
public class HexPiece
{
    public GameObject gameObject = new GameObject();
    public Vector3Int Cell;
    public bool Defeated;
    public void SetDefeated() => Defeated = true;
    public void RestoreFromDefeat() => Defeated = false;
}
public class HexBoard
{
    public readonly Dictionary<Vector3Int, HexTile> Tiles = new Dictionary<Vector3Int, HexTile>();
    public List<Combatant> Fighters;
    public HexTile GetHexTile(Vector3Int cell) => Tiles.TryGetValue(cell, out var tile) ? tile : null;
    public bool IsTileAvailable(Vector3Int cell) => Tiles.ContainsKey(cell) && !Fighters.Any(f => !f.Piece.Defeated && f.Cell == cell);
    public IEnumerable<Vector3Int> Neighbors(Vector3Int cell) => HexCoordinates.NeighborOffsets(cell.y).Select(o => cell + o).Where(Tiles.ContainsKey);
}
namespace HexCombat
{
    public class CombatSession { public static void ShowHealthPopup(Combatant c, int hp) { } }
    public static class MatchSetup { public static string[] PlayableClasses = { "bandido", "druida", "luchador", "sacerdote", "hechicero", "bardo" }; }
}
class Verify
{
    static int passed;
    static AbilityCatalog catalog;
    static void Assert(bool value, string label)
    {
        if (!value)
        {
            Console.WriteLine("FAIL " + label);
            Environment.Exit(1);
        }
        passed++;
        Console.WriteLine("OK " + label);
    }
    static Vector3Int C(int x, int y = 0) => new Vector3Int(x, y, 0);
    static void Run(IEnumerator enumerator) { while (enumerator.MoveNext()) if (enumerator.Current is IEnumerator child) Run(child); }
    static void LoadAssets()
    {
        var map = new Dictionary<string, ScriptableObject>();
        var entries = new List<(ScriptableObject obj, string text)>();
        foreach (string p in Directory.GetFiles("Assets/A_Code/Resources/Effects", "*.asset", SearchOption.AllDirectories))
        {
            ScriptableObject obj = p.Contains("Families") ? new EffectFamilyDefinition() : p.Contains("Types") ? new EffectTypeDefinition() : new StatusEffectDefinition();
            string yaml = File.ReadAllText(p);
            string guid = Regex.Match(File.ReadAllText(p + ".meta"), @"guid: (\w+)").Groups[1].Value;
            map[guid] = obj;
            entries.Add((obj, yaml));
            Resources.Assets.Add(obj);
        }
        foreach (var entry in entries)
        {
            foreach (FieldInfo field in entry.obj.GetType().GetFields())
            {
                string match = field.Name == "name" ? "m_Name" : field.Name;
                var m = Regex.Match(entry.text, @"(?m)^  " + match + @": ([^\r\n]*)");
                if (!m.Success) continue;
                string val = m.Groups[1].Value.Trim();
                if (field.FieldType == typeof(string)) field.SetValue(entry.obj, val.Trim('"'));
                else if (field.FieldType == typeof(bool)) field.SetValue(entry.obj, val == "1");
                else if (field.FieldType == typeof(int) && int.TryParse(val, out int n)) field.SetValue(entry.obj, n);
                else if (field.FieldType.IsEnum && int.TryParse(val, out int e)) field.SetValue(entry.obj, Enum.ToObject(field.FieldType, e));
                else if (typeof(ScriptableObject).IsAssignableFrom(field.FieldType))
                {
                    string guid = Regex.Match(val, @"guid: (\w+)").Groups[1].Value;
                    if (map.TryGetValue(guid, out var reference)) field.SetValue(entry.obj, reference);
                }
            }
        }
    }
    static Combatant Fighter(string id, TeamId team, int x, int y = 0, int lvl = 15)
    {
        var a = Combatant.Create(new HexPiece { Cell = C(x, y) }, catalog, id, lvl, team, new[] { 10, 10, 10, 10, 10 });
        a.SetMaxHealth(100);
        a.BeginTurn();
        return a;
    }
    static HexBoard Board(params Combatant[] fighters)
    {
        var b = new HexBoard { Fighters = fighters.ToList() };
        for (int x = 0; x < 8; x++) for (int y = 0; y < 3; y++) b.Tiles[C(x, y)] = new HexTile { position = C(x, y), zone = x < 4 ? BoardZone.Team1 : x > 5 ? BoardZone.Team2 : BoardZone.Neutral };
        return b;
    }
    static ActionResolution Cast(AbilityCaster caster, Combatant actor, string id, Combatant target, Vector3Int? cell = null)
    {
        var ability = catalog.FindAbility(id);
        if (!actor.Known.Contains(ability)) actor.Known.Add(ability);
        caster.BeginAction(actor);
        bool ok = false;
        Run(caster.TryCast(actor, ability, target, cell ?? (target != null ? target.Cell : actor.Cell), true, result => ok = result));
        if (!ok)
        {
            Console.WriteLine("Cast failed " + id + " " + caster.UnavailableReason(actor, ability, true));
            Environment.Exit(1);
        }
        var res = caster.CurrentAction;
        caster.EndAction();
        return res;
    }
    static void Main()
    {
        LoadAssets();
        catalog = AbilityCatalog.Load();
        Assert(CombatMath.SelfCheck(), "matemática, jerarquía real de assets, Lacerante/estado Sangrado");
        var raw = JsonUtility.FromJson<AbilityCatalogFile>(File.ReadAllText("Assets/A_Code/Resources/ability_catalog.json"));
        var all = raw.classes.SelectMany(x => x.abilities ?? Array.Empty<AbilityDefinition>()).ToArray();
        var runtime = all.Select(x => catalog.FindAbility(x.id)).ToArray();
        Assert(all.Length == 111 && runtime.All(x => x != null) && raw.states.Length == 40 && all.Sum(a => a.effects.Length) == 188, "catálogo 111 IDs, 188 efectos, 40 estados");
        var defined = runtime.Where(a => a.IsDefined).ToArray();
        foreach (var a in defined) if (AbilityCaster.DesignProblem(a) != null) throw new Exception(a.id + " " + AbilityCaster.DesignProblem(a));
        Assert(defined.Length == 26 && runtime.Count(a => AbilityCaster.DesignProblem(a) == null) == 26, "26 fichas definidas pasan validación; 85 pendientes bloqueadas");
        Assert(catalog.Find("asesino").parentId == "embaucador" && catalog.Find("centinela").parentId == "guerrero" && catalog.Find("tecnomante").parentId == "artificiero-arcano" && catalog.Find("brujo").parentId == "conjurador", "padres migrados");
        Assert(catalog.KnownAbilities("asesino", 15).Any(a => a.id == "A16") && catalog.KnownAbilities("asesino", 15).Any(a => a.name == "Fijar") && catalog.KnownAbilities("protector", 15).Any(a => a.id == "L35") && catalog.KnownAbilities("pacificador", 15).Any(a => a.id == "L26"), "herencia y traslado de niveles");
        Assert(catalog.HasControlArea("luchador") && !catalog.HasControlArea("bandido") && !catalog.HasControlArea("druida") && catalog.HasControlArea("guerrero"), "control según ficha");
        var pm = new MovementPoints();
        pm.BeginTurn(2);
        Assert(pm.SpendMove(1) && pm.SpendAction(0) && pm.MovePoints == 1 && pm.ActionPoints == 1, "PM y preparación 0 PA");
        Assert(pm.SpendAction(1) && !pm.CanWalk() && pm.MovePoints == 0, "PA cierra movimiento");
        pm.GrantMovement(1, true);
        Assert(pm.SpendMove(1) && !pm.CanWalk(), "Amago reabre exactamente un PM");
        pm.BeginEnemyBlock(true);
        Assert(pm.SpendDefense() && !pm.SpendDefense() && pm.ActionPoints == 0, "PA defensivo independiente");
        var a1 = Fighter("paladin", TeamId.Team1, 4);
        var enemy = Fighter("bandido", TeamId.Team2, 5);
        var b = Board(a1, enemy);
        var log = new CombatLog();
        var caster = new AbilityCaster(b, b.Fighters, log);
        var res = Cast(caster, a1, "S6", enemy);
        Assert(enemy.Health == 85 && res.Impacts.Single().AfterMitigation == 15, "Punición Cerca INT10 =15");
        enemy.Health = 100;
        enemy.Piece.Cell = C(6);
        a1.BeginTurn();
        res = Cast(caster, a1, "S6", enemy);
        Assert(enemy.Health == 90, "Punición Lejos INT10 =10");
        enemy.Health = 100;
        a1.Piece.Cell = C(0);
        enemy.Piece.Cell = C(3);
        a1.BeginTurn();
        res = Cast(caster, a1, "S6", enemy);
        Assert(enemy.Health == 85, "Punición zona propia =15");
        enemy.Piece.Cell = C(4);
        Assert(caster.TargetBlock(a1, catalog.FindAbility("S6"), enemy) != null, "fuera de alcance");
        a1.Piece.Cell = C(4);
        enemy.Piece.Cell = C(5);
        var bandit = Fighter("bandido", TeamId.Team1, 4);
        var druid = Fighter("druida-de-la-furia", TeamId.Team1, 4);
        b = Board(bandit, enemy);
        caster = new AbilityCaster(b, b.Fighters, log);
        enemy.Health = 100;
        Cast(caster, bandit, "A1", enemy);
        Assert(!enemy.Statuses.Has("bleed"), "Lacerante instantáneo no aplica Sangrado");
        enemy.Health = 100;
        b = Board(druid, enemy);
        caster = new AbilityCaster(b, b.Fighters, log);
        Cast(caster, druid, "D9", enemy);
        var bleed = enemy.Statuses.Find("bleed");
        Assert(bleed != null && bleed.Remaining == 3 && bleed.PeriodicDamage && enemy.Health < 100, "Rasgar impacto y DoT");
        int after = enemy.Health;
        caster.BeginAction(enemy);
        Run(caster.ApplyStartTurn(enemy));
        caster.EndAction();
        Assert(after - enemy.Health == bleed.Magnitude, "periódico al inicio");
        enemy.EndTurn();
        Assert(bleed.Remaining == 2, "duración al final");
        var statuses = new StatusSet();
        var stun = EffectLibrary.FindStatus("stun");
        statuses.Apply(new StatusInstance { Kind = "stun", Remaining = 1, Definition = stun });
        statuses.Apply(new StatusInstance { Kind = "stun", Remaining = 2, Definition = stun });
        Assert(statuses.Items.Count == 1 && statuses.Find("stun").Remaining == 2, "renovación de control");
        statuses.Apply(new StatusInstance { Kind = "bleed", Remaining = 3, SourceAbilityId = "D9", EffectId = "D9.02", PeriodicDamage = true, Definition = EffectLibrary.FindStatus("bleed") });
        statuses.Apply(new StatusInstance { Kind = "bleed", Remaining = 3, SourceAbilityId = "D15", EffectId = "D15.02", PeriodicDamage = true, Definition = EffectLibrary.FindStatus("bleed") });
        Assert(statuses.Periodics().Count == 2, "separación de periódicos de habilidades distintas");
        var l = Fighter("guerrero", TeamId.Team1, 4);
        enemy.Health = 100;
        enemy.Piece.Cell = C(5);
        b = Board(l, enemy);
        caster = new AbilityCaster(b, b.Fighters, log);
        Cast(caster, l, "L6", l);
        Assert(l.Movement.ActionPoints == 1 && l.Statuses.Has("combo"), "Combo preparación sin PA");
        var doubleHit = Cast(caster, l, "L1", enemy);
        Assert(doubleHit.Impacts.Count == 2 && !l.Statuses.Has("combo"), "consumo por evento y dos impactos");
        l.BeginTurn();
        Assert(l.CooldownOf(catalog.FindAbility("L6")) > 0, "enfriamiento primer turno completo");
        l.BeginTurn();
        Assert(l.CooldownOf(catalog.FindAbility("L6")) > 0, "enfriamiento segundo turno completo");
        l.BeginTurn();
        Assert(l.CooldownOf(catalog.FindAbility("L6")) == 0, "disponible después de dos turnos");
        var mover = Fighter("bandido", TeamId.Team1, 0);
        var tank = Fighter("luchador", TeamId.Team2, 3, 1);
        b = Board(mover, tank);
        Assert(MoveValidator.TryChoice(b, b.Fighters, mover, C(2), out var choice) && choice.Cost == 1 && choice.Path.Length == 3, "atajo recorre ruta válida");
        Assert(MoveValidator.TryChoice(b, b.Fighters, mover, C(3), out var forbidden) == false, "control impide atajo inalcanzable caminando");
        mover.Piece.Cell = C(1);
        Assert(MoveValidator.TryChoice(b, b.Fighters, mover, C(3), out var controlled) && !controlled.Shortcut && controlled.AbilityLocked && controlled.Cost == 2, "control solo caminando");
        mover.Statuses.Apply(new StatusInstance { Kind = "taunt", Remaining = 1, Source = tank, Definition = EffectLibrary.FindStatus("taunt") });
        Assert(!MoveValidator.ApproachAllowed(mover, C(1), C(0)), "provocado exige acercarse en cada paso");
        var trapper = Fighter("embaucador", TeamId.Team1, 4);
        var victim = Fighter("bandido", TeamId.Team2, 7);
        b = Board(trapper, victim);
        caster = new AbilityCaster(b, b.Fighters, log);
        Cast(caster, trapper, "A8", null, C(5));
        var trap = caster.Traps.Single();
        Assert(!trap.Armed && !caster.TrapVisibleTo(trap, TeamId.Team2), "trampa sin armar y oculta");
        victim.Piece.Cell = C(6);
        caster.BeginAction(victim);
        Run(caster.TriggerTraps(victim));
        caster.EndAction();
        Assert(caster.Traps.Count == 1, "trampa inactiva hasta cierre bloque");
        caster.ArmTeamTraps(TeamId.Team1);
        caster.BeginAction(victim);
        Run(caster.TriggerTraps(victim));
        caster.EndAction();
        Assert(caster.Traps.Count == 0 && victim.Statuses.Has("stun") && !victim.CanAct(), "activa al cruzar y aturde un turno");
        victim.EndTurn();
        Assert(!victim.Statuses.Has("stun"), "aturdimiento vence incluso perdiendo turno");
        var healer = Fighter("heraldo-del-amanecer", TeamId.Team1, 4);
        var ally = Fighter("luchador", TeamId.Team1, 5);
        ally.Health = 50;
        b = Board(healer, ally);
        caster = new AbilityCaster(b, b.Fighters, log);
        Cast(caster, healer, "D7", ally);
        Assert(healer.Movement.ActionPoints == 1, "uso gratuito de Regalo del Bosque");
        Cast(caster, healer, "D7", ally);
        Assert(healer.Movement.ActionPoints == 0, "siguiente Toque consume PA");
        var tank2 = Fighter("luchador", TeamId.Team1, 4);
        var hurt = Fighter("bandido", TeamId.Team1, 5);
        var attacker = Fighter("bandido", TeamId.Team2, 6);
        b = Board(tank2, hurt, attacker);
        caster = new AbilityCaster(b, b.Fighters, log);
        var defense = new AbilityDefinition { id = "test-defense", name = "Fixture", modality = "reaction", trigger = "afterImpact", actionCost = 1, range = 2, target = "ally", designState = "Definida", effects = new[] { new AbilityEffectDefinition { id = "t.1", kind = "modify", trigger = "afterImpact", parameter = "incomingDamage", operation = "Reducir", hasValue = true, value = 12, designState = "Definida", duration = 0 } } };
        tank2.Known.Add(defense);
        tank2.Movement.BeginEnemyBlock(true);
        hurt.Health = 5;
        hurt.ChangeHealth(-5);
        var action = caster.BeginAction(attacker);
        action.Impacts.Add(new ImpactRecord { Source = attacker, SourceTeam = attacker.Team, Target = hurt, TargetTeam = hurt.Team, AfterMitigation = 10, LifeLost = 5 });
        var choices = caster.DefenseOptions(tank2, action);
        Assert(choices.Count == 1 && !hurt.DefeatConfirmed, "ventana de defensa antes de confirmar derrota");
        Run(caster.UseReaction(choices[0]));
        Assert(hurt.Health == 5 && tank2.Movement.DefensivePoints == 0 && action.Impacts[0].Compensated == 5, "reversión de daño letal con PA defensivo");
        caster.EndAction();
        hurt.ChangeHealth(-5);
        hurt.ConfirmDefeat();
        Assert(hurt.Piece.Defeated && b.IsTileAvailable(hurt.Cell) && hurt.Restore(3), "confirmación de derrota y restauración");
        var amago = Fighter("bandido", TeamId.Team1, 4);
        amago.Movement.SpendAction(1);
        b = Board(amago);
        caster = new AbilityCaster(b, b.Fighters, log);
        var quick = caster.BeforeDamageOptions(amago);
        Assert(quick.Count == 1, "ventana Amago");
        Run(caster.UseReaction(quick[0]));
        Assert(amago.Movement.CanWalk() && amago.Movement.MovePoints == 1, "Amago 1 PM tras PA");
        amago.BeginRound(2);
        Assert(amago.CooldownOf(catalog.FindAbility("A4")) > 0, "Amago ronda posterior 1");
        amago.BeginRound(3);
        Assert(amago.CooldownOf(catalog.FindAbility("A4")) > 0, "Amago ronda posterior 2");
        amago.BeginRound(4);
        Assert(amago.CooldownOf(catalog.FindAbility("A4")) == 0, "Amago disponible tras dos rondas");
        var bard = Fighter("bardo", TeamId.Team1, 0);
        var healer2 = Fighter("sacerdote", TeamId.Team1, 1);
        var melee = Fighter("bandido", TeamId.Team1, 2);
        var range = Fighter("hechicero", TeamId.Team1, 3);
        var guard = Fighter("luchador", TeamId.Team1, 4);
        var foe = Fighter("bandido", TeamId.Team2, 7);
        var turn = new TurnManager();
        turn.StartBattle(new List<Combatant> { healer2, melee, range, guard, bard, foe }, TeamId.Team1);
        Assert(turn.Queue.SequenceEqual(new[] { bard, guard, melee, range, healer2 }) && turn.Active == bard, "orden fijo");
        foreach (var f in new[] { bard, guard, melee, range, healer2 })
        {
            turn.CompleteTurnStart(f);
            turn.EndPieceTurn();
        }
        Assert(turn.ActiveTeam == TeamId.Team2 && guard.Movement.DefensivePoints == 1 && turn.Round == 1, "inicio bloque enemigo y PA defensivo");
        turn.CompleteTurnStart(foe);
        turn.EndPieceTurn();
        Assert(turn.Round == 2 && turn.Active == bard, "nueva ronda tras dos bloques");
        var minion = Combatant.CreateMinion(new HexPiece { Cell = C(0, 1) }, guard, new MinionDefinition { name = "fixture", role = Role.Mdps, health = 12, attributes = new[] { 1, 2, 3, 4, 5 }, abilityIds = new[] { "L1" } }, catalog);
        turn = new TurnManager();
        turn.StartBattle(new List<Combatant> { minion, melee, guard, foe }, TeamId.Team1);
        Assert(turn.Queue.SequenceEqual(new[] { guard, minion, melee }) && minion.Health == 12 && minion.Known.Count == 1, "esbirro adicional tras invocador y perfil propio");
        foe.SetController(guard);
        Assert(foe.Team == TeamId.Team1 && foe.TurnOwner == guard, "embelesamiento cambia equipo y dueño de turno");
        foe.SetController(null);
        Assert(foe.Team == TeamId.Team2, "devuelve equipo original");
        var simultaneous = new ActionResolution(attacker);
        simultaneous.Impacts.Add(new ImpactRecord { Source = attacker, SourceTeam = TeamId.Team2, Target = hurt, TargetTeam = TeamId.Team1, AfterMitigation = 20, LifeLost = 5 });
        simultaneous.Impacts.Add(new ImpactRecord { Source = hurt, SourceTeam = TeamId.Team1, Target = attacker, TargetTeam = TeamId.Team2, AfterMitigation = 20, LifeLost = 3 });
        Assert(ActionResolution.DetermineWinner(true, true, simultaneous) == TeamId.Team1, "derrota simultánea empatada: pierde atacante");
        simultaneous.Impacts[0].AfterMitigation = 21;
        Assert(ActionResolution.DetermineWinner(true, true, simultaneous) == TeamId.Team2, "derrota simultánea: cuenta daño mitigado, incluso exceso de vida");
        Assert(ActionResolution.DetermineWinner(false, false, simultaneous) == null, "sin victoria hasta confirmación");
        var master = Fighter("asesino", TeamId.Team1, 3);
        var friend = Fighter("luchador", TeamId.Team1, 4, 1);
        var victimA = Fighter("bandido", TeamId.Team2, 6);
        var victimB = Fighter("bandido", TeamId.Team2, 5, 1);
        b = Board(master, friend, victimA, victimB);
        caster = new AbilityCaster(b, b.Fighters, log);
        Cast(caster, master, "A18", null, C(5));
        Assert(caster.Traps.Single().Armed, "Maestro Trampero arma inmediatamente y permite alcance largo");
        caster.BeginAction(victimA);
        Run(caster.TriggerTraps(victimA));
        var trapAction = caster.CurrentAction;
        caster.EndAction();
        Assert(trapAction.Impacts.Count == 2 && victimA.Health < 100 && victimB.Health < 100 && master.Health == 100 && friend.Health == 100, "trampa de área afecta solo enemigos");
        Assert(victimA.Statuses.Has("silence") && victimB.Statuses.Has("silence") && !friend.Statuses.Has("silence"), "estado de trampa de área solo a enemigos");
        Assert(!MoveValidator.InAbilityRange(b, master, master.Cell, 1) && MoveValidator.InAbilityRange(b, master, C(3), 0), "distancia exacta: objetivo propio requiere alcance 0 o permiso explícito");
        master.Statuses.Apply(new StatusInstance { Kind = "paralyze", Remaining = 1, Definition = EffectLibrary.FindStatus("paralyze") });
        Assert(!MoveValidator.CanWalk(master), "Parálisis impide caminar");
        var owner = Fighter("luchador", TeamId.Team2, 6);
        var charmed = Fighter("bandido", TeamId.Team1, 0);
        var other = Fighter("druida", TeamId.Team1, 1);
        var roundManager = new TurnManager();
        roundManager.StartBattle(new List<Combatant> { charmed, other, owner }, TeamId.Team1);
        roundManager.CompleteTurnStart(charmed);
        roundManager.EndPieceTurn();
        roundManager.CompleteTurnStart(other);
        roundManager.EndPieceTurn();
        charmed.SetController(owner);
        roundManager.QueueFollower(charmed);
        Assert(!roundManager.Queue.Contains(charmed), "embelesamiento no concede segundo turno en la ronda");
        Console.WriteLine("PASSED " + passed);
    }
}
