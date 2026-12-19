using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace WesterosKings;

public class CampLogic : MissionLogic
{
	private class Duty
	{
		public string Id;

		public string Hint;

		public string Ask;

		public string Start;

		public string Done;

		public float Need;

		public float Prog;

		public bool Finished;

		public bool Hinted;

		public Func<Vec3> At;
	}

	private readonly Hero _knight;

	private readonly Action<Mission> _then;

	private readonly CampReport _r = new CampReport();

	private Team _team;

	private Team _foes;

	private Vec2 _c;

	private float _a0;

	private float _t;

	private bool _ready;

	private bool _ended;

	private int _props;

	private Agent _k;

	private Agent _horse;

	private Vec3 _seatK;

	private readonly List<Agent> _men = new List<Agent>();

	private readonly List<Agent> _heroes = new List<Agent>();

	private readonly List<Agent> _foesList = new List<Agent>();

	private readonly Dictionary<Agent, Vec3> _seat = new Dictionary<Agent, Vec3>();

	private readonly Dictionary<Agent, string> _pose = new Dictionary<Agent, string>();

	private readonly Dictionary<Agent, string> _rest = new Dictionary<Agent, string>();

	private readonly HashSet<Agent> _returning = new HashSet<Agent>();

	private readonly HashSet<Agent> _inSet = new HashSet<Agent>();

	private readonly Dictionary<Agent, Vec3> _picket = new Dictionary<Agent, Vec3>();

	private readonly HashSet<Agent> _ridden = new HashSet<Agent>();

	private float _picketT;

	private float _poseT;

	private float _banterAt;

	private float _barkAt;

	private float _eventAt = -1f;

	private float _keyWait;

	private float _downAt = -1f;

	private float _fightOverAt = -1f;

	private bool _approached;

	private bool _typing;

	private bool _alarm;

	private bool _thenDone;

	private float _strT;

	private Vec2 _armsAt;

	private Vec2 _postAt;

	private Vec2 _postFace;

	private readonly List<Duty> _duties = new List<Duty>();

	private Duty _doing;

	private Agent _deserter;

	private float _desT;

	private Agent _stranger;

	private bool _strangerArrived;

	private string _where = "the road";

	private readonly List<Vec2[]> _feet = new List<Vec2[]>();

	private static readonly string[] Barks = new string[8] { "Someone throws another branch on the fire. Sparks go up into the dark.", "Down by the cook-fire a man is arguing that his mother's stew was better.", "A horse stamps and blows on the line; one of the men goes to quiet it.", "Somebody is humming an old tune from home under his breath.", "Dice rattle on a shield by the tents, and someone curses his luck.", "An owl calls out in the dark beyond the firelight.", "A man laughs too loud at his own jest, and is told to shut it.", "The wind turns and the smoke blows into everyone's eyes." };

	private static string SitPose
	{
		get
		{
			string text = (Cfg.S.CampSitPose ?? string.Empty).Trim();
			return (!text.StartsWith("act_")) ? "act_sit_idle_on_floor_1" : text;
		}
	}

	private static string SleepPose
	{
		get
		{
			string text = (Cfg.S.CampSleepPose ?? string.Empty).Trim();
			return (!text.StartsWith("act_")) ? "act_dungeon_prisoner_sleep_cycle" : text;
		}
	}

	private bool Solo => _knight == null;

	private int Companions
	{
		get
		{
			try
			{
				return MobileParty.MainParty.MemberRoster.GetTroopRoster().Count((TroopRosterElement e) => e.Character != null && e.Character.IsHero && e.Character.HeroObject != Hero.MainHero && !e.Character.HeroObject.IsWounded);
			}
			catch
			{
				return 0;
			}
		}
	}

	public CampLogic(Hero knight, Action<Mission> then)
	{
		_knight = knight;
		_then = then;
		_r.Knight = knight;
		_r.Solo = knight == null;
	}

	private static Vec2 Dir(float a)
	{
		return new Vec2((float)Math.Cos(a), (float)Math.Sin(a));
	}

	private static float Rad(float deg)
	{
		return deg * (float)Math.PI / 180f;
	}

	public override void AfterStart()
	{
		base.AfterStart();
		try
		{
			try
			{
				base.Mission.SetMissionMode(MissionMode.StartUp, atStart: true);
			}
			catch
			{
			}
			Clan playerClan = Clan.PlayerClan;
			_team = base.Mission.Teams.Add(BattleSideEnum.Defender, (uint)(((int?)playerClan?.Color) ?? (-7706054)), (uint)(((int?)playerClan?.Color2) ?? (-12965350)), playerClan?.Banner);
			base.Mission.PlayerTeam = _team;
			try
			{
				_where = ((Solo || string.IsNullOrEmpty(KnightMind.I.St.CampNear)) ? W.NearName(MobileParty.MainParty) : KnightMind.I.St.CampNear);
			}
			catch
			{
			}
			_c = FindCenter();
			_a0 = MBRandom.RandomFloat * 6.2832f;
			Pitch();
			People();
			_ready = true;
			_banterAt = 60f + MBRandom.RandomFloat * 30f;
			_barkAt = 25f;
			if (MBRandom.RandomFloat < Cfg.S.CampEventChance)
			{
				_eventAt = 80f + MBRandom.RandomFloat * 100f;
			}
			Cfg.Log("Camp: pitched (" + _props + " props, " + _men.Count + " men, " + _heroes.Count + " companions" + ((_k == null) ? string.Empty : (", " + _knight.Name)) + ")" + ((!(_eventAt > 0f)) ? string.Empty : ", something stirs tonight") + ".");
		}
		catch (Exception ex)
		{
			Cfg.Log("camp pitch: " + ex);
		}
	}

	private float Terrain(Vec2 p)
	{
		try
		{
			return base.Mission.Scene.GetTerrainHeight(p);
		}
		catch
		{
			return 0f;
		}
	}

	private float GroundAt(Vec2 p)
	{
		float num = Terrain(p);
		try
		{
			return base.Mission.Scene.GetGroundHeightAtPosition(new Vec3(p.x, p.y, num + 1.5f));
		}
		catch
		{
			return num;
		}
	}

	private bool Blocked(Vec2 p)
	{
		try
		{
			float num = Terrain(p);
			if (base.Mission.Scene.RayCastForClosestEntityOrTerrain(new Vec3(p.x, p.y, num + 20f), new Vec3(p.x, p.y, num - 0.5f), out float _, out Vec3 closestPoint, 0.01f, BodyFlags.CommonFocusRayCastExcludeFlags) && closestPoint.z > num + 0.45f)
			{
				return true;
			}
			float waterLevelAtPosition = base.Mission.Scene.GetWaterLevelAtPosition(p, useWaterRenderer: false, checkWaterBodyEntities: false);
			if (waterLevelAtPosition > -500f && waterLevelAtPosition > num - 0.1f)
			{
				return true;
			}
			if (!base.Mission.IsPositionInsideBoundaries(p))
			{
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	private int BlockedAround(Vec2 p, float r, int n)
	{
		int num = (Blocked(p) ? 1 : 0);
		for (int i = 0; i < n; i++)
		{
			if (Blocked(p + Dir((float)i * 6.2832f / (float)n) * r))
			{
				num++;
			}
		}
		return num;
	}

	private float Rough(Vec2 p, float r)
	{
		float num = 1E+09f;
		float num2 = -1E+09f;
		for (int i = 0; i <= 8; i++)
		{
			Vec2 p2 = ((i != 0) ? (p + Dir((float)i * 0.7854f) * r) : p);
			float val = Terrain(p2);
			num = Math.Min(num, val);
			num2 = Math.Max(num2, val);
		}
		return num2 - num;
	}

	private Vec2 FindCenter()
	{
		Vec2 vec = Vec2.Zero;
		int num = 0;
		try
		{
			foreach (KeyValuePair<string, ICollection<Vec2>> boundary in base.Mission.Boundaries)
			{
				foreach (Vec2 item in boundary.Value)
				{
					vec += item;
					num++;
				}
			}
		}
		catch
		{
		}
		if (num > 0)
		{
			vec *= 1f / (float)num;
		}
		else
		{
			base.Mission.Scene.GetSceneLimits(out var min, out var max);
			vec = new Vec2((min.x + max.x) / 2f, (min.y + max.y) / 2f);
		}
		Vec2 result = vec;
		float num2 = float.MaxValue;
		float[] array = new float[4] { 0f, 14f, 28f, 42f };
		foreach (float num3 in array)
		{
			for (int j = 0; j < ((num3 == 0f) ? 1 : 10); j++)
			{
				Vec2 vec2 = vec + Dir((float)j * 0.628f) * num3;
				try
				{
					if (!base.Mission.IsPositionInsideBoundaries(vec2))
					{
						continue;
					}
				}
				catch
				{
				}
				float num4 = Rough(vec2, 12f) * 2f + (float)BlockedAround(vec2, 10f, 10) * 1.5f + num3 * 0.02f;
				if (num4 < num2)
				{
					num2 = num4;
					result = vec2;
				}
			}
		}
		Cfg.Log("Camp: ground chosen (score " + num2.ToString("0.0") + ").");
		return result;
	}

	private GameEntity Place(Vec2 at, Vec2 face, float extraTurn, params string[] names)
	{
		foreach (string text in names)
		{
			try
			{
				Vec2 vec = face;
				if (vec.LengthSquared < 0.01f)
				{
					vec = new Vec2(0f, 1f);
				}
				vec.Normalize();
				MatrixFrame identity = MatrixFrame.Identity;
				identity.rotation.RotateAboutUp((float)Math.Atan2(0f - vec.x, vec.y) + extraTurn);
				float num = Terrain(at);
				for (int j = 0; j < 4; j++)
				{
					num = Math.Min(num, Terrain(at + Dir((float)j * 1.5708f) * 1.2f));
				}
				identity.origin = new Vec3(at.x, at.y, num - 0.05f);
				GameEntity gameEntity = GameEntity.Instantiate(base.Mission.Scene, text, identity, true);
				if (gameEntity != null)
				{
					_props++;
					return gameEntity;
				}
			}
			catch (Exception ex)
			{
				Cfg.Log("camp prop " + text + ": " + ex.Message);
			}
		}
		Cfg.Log("Camp: no prop among " + string.Join("/", names));
		return null;
	}

	private static Vec2[] Box(GameEntity e, float pad)
	{
		try
		{
			e.RecomputeBoundingBox();
		}
		catch
		{
		}
		Vec3 globalBoxMin = e.GlobalBoxMin;
		Vec3 globalBoxMax = e.GlobalBoxMax;
		return new Vec2[2]
		{
			new Vec2(globalBoxMin.x - pad, globalBoxMin.y - pad),
			new Vec2(globalBoxMax.x + pad, globalBoxMax.y + pad)
		};
	}

	private static bool Overlap(Vec2[] a, Vec2[] b)
	{
		return a[0].x < b[1].x && b[0].x < a[1].x && a[0].y < b[1].y && b[0].y < a[1].y;
	}

	private bool Clear(Vec2[] f)
	{
		return !_feet.Any((Vec2[] x) => Overlap(x, f));
	}

	private void Keep(Vec2 at, float r)
	{
		_feet.Add(new Vec2[2]
		{
			new Vec2(at.x - r, at.y - r),
			new Vec2(at.x + r, at.y + r)
		});
	}

	private GameEntity PlaceRoomy(float ang, float r, float pad, Func<Vec2, Vec2> face, float turn, out Vec2 where, params string[] names)
	{
		where = _c + Dir(ang) * r;
		float[] array = new float[5] { 0f, 2.5f, 5f, 7.5f, 10f };
		foreach (float num in array)
		{
			float[] array2 = new float[5]
			{
				0f,
				Rad(10f),
				0f - Rad(10f),
				Rad(20f),
				0f - Rad(20f)
			};
			foreach (float num2 in array2)
			{
				Vec2 vec = _c + Dir(ang + num2) * (r + num);
				if (BlockedAround(vec, 2.5f, 6) > 2)
				{
					continue;
				}
				GameEntity gameEntity = Place(vec, face(vec), turn, names);
				if (gameEntity == null)
				{
					return null;
				}
				Vec2[] array3 = Box(gameEntity, pad);
				if (array3[1].x - array3[0].x < 1.5f + 2f * pad || array3[1].y - array3[0].y < 1.5f + 2f * pad)
				{
					array3 = new Vec2[2]
					{
						new Vec2(vec.x - 4.5f - pad, vec.y - 4.5f - pad),
						new Vec2(vec.x + 4.5f + pad, vec.y + 4.5f + pad)
					};
				}
				if (Clear(array3))
				{
					_feet.Add(array3);
					where = vec;
					return gameEntity;
				}
				try
				{
					gameEntity.Remove(0);
					_props--;
				}
				catch
				{
					try
					{
						gameEntity.SetVisibilityExcludeParents(visible: false);
					}
					catch
					{
					}
				}
			}
		}
		Cfg.Log("Camp: no room for " + names[0] + ".");
		return null;
	}

	private void Firelight(Vec2 at, float radius, float intensity)
	{
		try
		{
			GameEntity gameEntity = GameEntity.CreateEmpty(base.Mission.Scene, isModifiableFromEditor: false, createPhysics: false, callScriptCallbacks: false);
			MatrixFrame frame = MatrixFrame.Identity;
			frame.origin = new Vec3(at.x, at.y, GroundAt(at) + 1.1f);
			gameEntity.SetGlobalFrame(in frame);
			Light light = Light.CreatePointLight(radius);
			light.LightColor = new Vec3(1f, 0.55f, 0.25f);
			light.Intensity = intensity;
			try
			{
				light.SetLightFlicker(0.25f, 0.35f);
			}
			catch
			{
			}
			try
			{
				light.ShadowEnabled = true;
			}
			catch
			{
			}
			gameEntity.AddLight(light);
		}
		catch (Exception ex)
		{
			Cfg.Log("camp light: " + ex.Message);
		}
	}

	private string[] TentsFor(Hero k)
	{
		string text = ((((k == null) ? Hero.MainHero.Culture : k.Culture) == null) ? string.Empty : ((k == null) ? Hero.MainHero.Culture : k.Culture).StringId).ToLowerInvariant();
		if (!text.Contains("dorn") && !text.Contains("aserai") && !text.Contains("ghis") && !text.Contains("yiti"))
		{
			if (!text.Contains("khuzait") && !text.Contains("dothrak"))
			{
				if (!text.Contains("free") && !text.Contains("battania") && !text.Contains("wildling"))
				{
					if (!text.Contains("north") && !text.Contains("sturgia") && !text.Contains("iron") && !text.Contains("watch"))
					{
						return new string[4] { "tent_vlandia_a", "tent_vlandia_b", "tent_vlandia_c", "tent_empire_c" };
					}
					return new string[2] { "sturgia_village_tent_a", "sturgia_village_tent_b" };
				}
				return new string[5] { "tents_pict_a", "tents_pict_b", "tents_pict_c", "tents_pict_d", "tents_pict_e" };
			}
			return new string[2] { "khuzait_tent_a", "khuzait_tent_b" };
		}
		return new string[4] { "tent_aserai_a", "tent_aserai_b", "tent_aserai_c", "tent_aserai_d" };
	}

	private string RackFor(Hero k)
	{
		string text = ((k == null || k.Culture == null) ? string.Empty : k.Culture.StringId).ToLowerInvariant();
		return (!text.Contains("dorn") && !text.Contains("aserai")) ? ((!text.Contains("north") && !text.Contains("sturgia")) ? "weapon_rack_vlandia_a" : "weapon_rack_sturgia_a") : "weapon_rack_aserai_a";
	}

	private Vec2 Spot(float ang, float r, float clearR)
	{
		Vec2 result = _c + Dir(ang) * r;
		int num = int.MaxValue;
		float[] array = new float[3] { 0f, 3f, 6f };
		foreach (float num2 in array)
		{
			float[] array2 = new float[5]
			{
				0f,
				Rad(8f),
				0f - Rad(8f),
				Rad(16f),
				0f - Rad(16f)
			};
			foreach (float num3 in array2)
			{
				Vec2 vec = _c + Dir(ang + num3) * (r + num2);
				int num4 = BlockedAround(vec, clearR, 6);
				if (num4 < num)
				{
					num = num4;
					result = vec;
					if (num4 == 0)
					{
						return result;
					}
				}
			}
		}
		return result;
	}

	private void Pitch()
	{
		float turn = Rad(Cfg.S.CampTentTurn + 180f);
		GameEntity gameEntity = Place(_c, Dir(_a0), 0f, "campfire", "fire_stones_bonfire");
		Keep(_c, (!Solo) ? 5f : 3.8f);
		Firelight(_c, (!Solo) ? 14f : 11f, (!Solo) ? 120f : 90f);
		Vec2 vec = Spot(_a0 - Rad(80f), (!Solo) ? 9f : 7f, 2f);
		Vec2 vec2 = Spot(_a0 + Rad(80f), (!Solo) ? 13f : 9f, 3f);
		bool flag = !Solo || MobileParty.MainParty.MemberRoster.TotalHealthyCount >= 8;
		if (flag)
		{
			Keep(vec, 3.2f);
		}
		Keep(vec2, 4f);
		_postAt = Spot(_a0 + Rad(35f), (!Solo) ? 20f : 15f, 1.5f);
		_postFace = _postAt - _c;
		_postFace.Normalize();
		Keep(_postAt, 2f);
		string[] array = TentsFor(_knight);
		int num = 0;
		try
		{
			num = (((_knight == null) ? null : _knight.PartyBelongedTo)?.MemberRoster.TotalHealthyCount ?? 0) + MobileParty.MainParty.MemberRoster.TotalHealthyCount;
		}
		catch
		{
		}
		int num2 = ((!Solo) ? Math.Max(3, Math.Min(5, 2 + num / 20)) : Math.Max(1, Math.Min(3, 1 + Companions / 2)));
		float num3 = ((!Solo) ? 11f : 8f);
		int num4 = 0;
		for (int i = 0; i < num2; i++)
		{
			float num5 = ((i != 0) ? ((float)((i + 1) / 2) * Rad(34f) * (float)((i % 2 == 1) ? 1 : (-1))) : 0f);
			float ang = _a0 + (float)Math.PI + num5;
			string text = ((i != 0) ? array[MBRandom.RandomInt(array.Length)] : array[array.Length - 1]);
			Vec2 where;
			GameEntity gameEntity2 = PlaceRoomy(ang, (i != 0) ? (num3 + MBRandom.RandomFloat * 1.5f) : (num3 + 1f), 0.8f, (Vec2 x) => _c - x, turn, out where, text, "tent_vlandia_a");
			if (gameEntity2 == null)
			{
				continue;
			}
			num4++;
			Vec2 vec3 = _c - where;
			vec3.Normalize();
			Vec2 vec4 = new Vec2(0f - vec3.y, vec3.x);
			if (i == 0)
			{
				Vec2 vec5 = where + vec3 * ((!Solo) ? 5f : 4f);
				_armsAt = vec5 + vec4 * 2.2f;
				if (Solo)
				{
					Place(_armsAt, vec3, 0f, "bd_chest_a", "crate_a");
				}
				else
				{
					Place(_armsAt, vec3, 0f, "shop_prop_merchantarmory_heavy_c", "bd_chest_a");
					Place(vec5 - vec4 * 2.2f, vec3, 0f, RackFor(_knight), "weapon_rack_a");
				}
				Place(vec5 + vec4 * 3.6f, vec3, 0f, "torch_outdoors_a_burning");
				Keep(_armsAt, 1.2f);
			}
		}
		if (_armsAt == Vec2.Zero)
		{
			_armsAt = _c + Dir(_a0 + (float)Math.PI) * 5f;
		}
		if (flag)
		{
			Place(vec, _c - vec, 0f, "campfire", "fire_stones_bonfire");
			Place(vec, _c - vec, 0f, "kitchen_cauldron", "foods_cauldron_stew", "cauldron");
			Vec2 vec6 = vec - _c;
			vec6.Normalize();
			Vec2 vec7 = new Vec2(0f - vec6.y, vec6.x);
			Place(vec + vec6 * 2.2f + vec7 * 1.2f, _c - vec, 0f, "bd_barrel_a");
			Place(vec + vec6 * 2.2f - vec7 * 1.2f, _c - vec, 0f, "bd_sack_heap_a", "crate_a");
			Firelight(vec, 7f, 60f);
		}
		else
		{
			Place(_c + Dir(_a0 - Rad(70f)) * 1.6f, _c, 0f, "kitchen_cauldron", "foods_cauldron_stew", "cauldron");
		}
		Place(vec2, _c - vec2, 0f, "bd_trough_a");
		Horses(vec2, _c - vec2);
		Place(_postAt + new Vec2(0f - _postFace.y, _postFace.x) * 1.2f, _postFace, 0f, "torch_outdoors_a_burning");
		Cfg.Log("Camp: " + num4 + " of " + num2 + " tents pitched on clear ground.");
		Duties();
	}

	private void Horses(Vec2 line, Vec2 face)
	{
		face.Normalize();
		Vec2 vec = new Vec2(0f - face.y, face.x);
		try
		{
			Equipment equipment = ((_knight == null) ? Hero.MainHero.BattleEquipment : _knight.BattleEquipment);
			EquipmentElement horse = equipment?[EquipmentIndex.ArmorItemEndSlot] ?? EquipmentElement.Invalid;
			if (!horse.IsEmpty)
			{
				_horse = Beast(horse, equipment[EquipmentIndex.HorseHarness], line + vec * 1.6f + face * 1f, face);
			}
			if (Solo)
			{
				int num = 0;
				{
					foreach (TroopRosterElement item in (from x in MobileParty.MainParty.MemberRoster.GetTroopRoster()
						where x.Character != null && x.Character.IsHero && x.Character.HeroObject != Hero.MainHero
						select x).Take(3))
					{
						Equipment battleEquipment = item.Character.HeroObject.BattleEquipment;
						if (battleEquipment != null && !battleEquipment[EquipmentIndex.ArmorItemEndSlot].IsEmpty)
						{
							Beast(battleEquipment[EquipmentIndex.ArmorItemEndSlot], battleEquipment[EquipmentIndex.HorseHarness], line - vec * (1.6f + (float)num * 1.8f) + face * 1f, face);
							num++;
						}
					}
					return;
				}
			}
			ItemObject itemObject = MBObjectManager.Instance.GetObject<ItemObject>("sumpter_horse") ?? MBObjectManager.Instance.GetObject<ItemObject>("mule");
			if (itemObject != null)
			{
				for (int i = 0; i < 2; i++)
				{
					Beast(new EquipmentElement(itemObject), EquipmentElement.Invalid, line - vec * (1.6f + (float)i * 1.8f) + face * 1f, face);
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("camp horses: " + ex.Message);
		}
	}

	private Agent Beast(EquipmentElement horse, EquipmentElement harness, Vec2 at, Vec2 face)
	{
		try
		{
			Vec3 initialPosition = new Vec3(at.x, at.y, GroundAt(at));
			Vec2 initialDirection = face;
			initialDirection.Normalize();
			Agent agent = base.Mission.SpawnMonster(horse, harness, in initialPosition, in initialDirection);
			if (agent != null)
			{
				try
				{
					agent.SetMaximumSpeedLimit(0f, isMultiplier: false);
				}
				catch
				{
				}
				try
				{
					agent.SetIsAIPaused(isPaused: true);
				}
				catch
				{
				}
				_picket[agent] = agent.Position;
			}
			return agent;
		}
		catch (Exception ex)
		{
			Cfg.Log("camp beast: " + ex.Message);
			return null;
		}
	}

	private void Duties()
	{
		Hero knight = _knight;
		string text = ((knight == null) ? "your" : string.Concat(knight.Name, "'s"));
		string text2 = null;
		try
		{
			EquipmentElement equipmentElement = knight?.BattleEquipment[EquipmentIndex.ArmorItemEndSlot] ?? EquipmentElement.Invalid;
			if (!equipmentElement.IsEmpty)
			{
				text2 = equipmentElement.Item.Name.ToString();
			}
		}
		catch
		{
		}
		if (_horse != null)
		{
			_duties.Add(new Duty
			{
				Id = "horse",
				Need = 15f,
				At = () => (_horse == null || !_horse.IsActive()) ? Vec3.Invalid : _horse.Position,
				Hint = "See to " + text + " horse" + ((text2 == null) ? string.Empty : (" (" + text2 + ")")),
				Ask = "see to my horse",
				Start = "You rub the horse down, check the hooves, and see the nosebag filled.",
				Done = "The horse is seen to - watered, brushed, hooves picked clean."
			});
		}
		_duties.Add(new Duty
		{
			Id = "arms",
			Need = 20f,
			At = () => new Vec3(_armsAt.x, _armsAt.y, GroundAt(_armsAt)),
			Hint = ((!Solo) ? ("See to " + text + " arms and harness") : "See to your gear"),
			Ask = "see to my arms and harness",
			Start = "You sit down with oil, rag and whetstone.",
			Done = "Mail oiled, straps mended, the edge honed. Fit for the morning."
		});
		_duties.Add(new Duty
		{
			Id = "watch",
			Need = 45f,
			At = () => new Vec3(_postAt.x, _postAt.y, GroundAt(_postAt)),
			Hint = ((!Solo) ? "Keep the first watch" : "Keep watch a while"),
			Ask = "keep the first watch",
			Start = "You take the watch, your back to the fire so your eyes keep the dark.",
			Done = ((!Solo || Companions != 0) ? "Your watch is done. You wake the next one and go back to the fire." : "Nothing out there but the wind. You bank the fire and lie down with your sword close.")
		});
		if (_duties.Count > 0 && !Solo)
		{
			_r.Ordered = _duties[MBRandom.RandomInt(_duties.Count)].Id;
		}
	}

	private Agent Man(CharacterObject ch, Vec2 at, Vec2 face, bool civilian, Team team)
	{
		Vec3 pos = new Vec3(at.x, at.y, GroundAt(at));
		bool flag = civilian;
		civilian = civilian && ch.IsHero;
		Equipment eq = ((!ch.IsHero) ? null : ((!civilian) ? ch.HeroObject.BattleEquipment : ch.HeroObject.CivilianEquipment));
		if (!ch.IsHero && flag)
		{
			eq = AtRest(ch.FirstBattleEquipment);
		}
		return SceneCast.Spawn(ch, pos, new Vec3(face.x, face.y), eq, civilian, team);
	}

	private static Equipment AtRest(Equipment src)
	{
		if (src == null)
		{
			return null;
		}
		try
		{
			Equipment equipment = new Equipment(src);
			equipment[EquipmentIndex.NumAllWeaponSlots] = EquipmentElement.Invalid;
			for (EquipmentIndex equipmentIndex = EquipmentIndex.WeaponItemBeginSlot; equipmentIndex < EquipmentIndex.NumAllWeaponSlots; equipmentIndex++)
			{
				ItemObject item = equipment[equipmentIndex].Item;
				if (item != null)
				{
					ItemObject.ItemTypeEnum itemType = item.ItemType;
					if (itemType == ItemObject.ItemTypeEnum.Shield || itemType == ItemObject.ItemTypeEnum.Polearm || itemType == ItemObject.ItemTypeEnum.TwoHandedWeapon || itemType == ItemObject.ItemTypeEnum.Bow || itemType == ItemObject.ItemTypeEnum.Crossbow || itemType == ItemObject.ItemTypeEnum.Arrows || itemType == ItemObject.ItemTypeEnum.Bolts || itemType == ItemObject.ItemTypeEnum.Thrown)
					{
						equipment[equipmentIndex] = EquipmentElement.Invalid;
					}
				}
			}
			return equipment;
		}
		catch
		{
			return src;
		}
	}

	private void People()
	{
		Hero mainHero = Hero.MainHero;
		Vec2 direction = Dir(_a0 + (float)Math.PI);
		Vec2 p = _c + Dir(_a0) * 3.4f;
		Vec3 position = new Vec3(p.x, p.y, GroundAt(p));
		AgentBuildData agentBuildData = new AgentBuildData(CharacterObject.PlayerCharacter).TroopOrigin(new SimpleAgentOrigin(CharacterObject.PlayerCharacter)).Team(_team).InitialPosition(in position)
			.InitialDirection(in direction)
			.Controller(AgentControllerType.Player)
			.NoHorses(noHorses: true)
			.Equipment((!Cfg.S.CampInArmour) ? mainHero.CivilianEquipment : mainHero.BattleEquipment)
			.CivilianEquipment(!Cfg.S.CampInArmour);
		Agent agent = base.Mission.SpawnAgent(agentBuildData, false, (Equipment)null, (ItemObject)null);
		if (base.Mission.MainAgent == null && agent != null)
		{
			base.Mission.MainAgent = agent;
		}
		try
		{
			agent.WieldInitialWeapons();
		}
		catch
		{
		}
		if (_knight != null && _knight.IsAlive)
		{
			Vec2 vec = _c + Dir(_a0 + Rad(150f)) * 2.9f;
			_seatK = new Vec3(vec.x, vec.y, GroundAt(vec));
			_k = Man(_knight.CharacterObject, vec, _c - vec, !Cfg.S.CampInArmour, _team);
			if (_k != null)
			{
				_seat[_k] = _seatK;
				try
				{
					_k.SetMortalityState(Agent.MortalityState.Invulnerable);
				}
				catch
				{
				}
			}
		}
		List<Hero> list = new List<Hero>();
		MobileParty[] array = new MobileParty[2]
		{
			MobileParty.MainParty,
			(_knight == null) ? null : _knight.PartyBelongedTo
		};
		foreach (MobileParty mobileParty in array)
		{
			if (mobileParty == null)
			{
				continue;
			}
			foreach (TroopRosterElement item in mobileParty.MemberRoster.GetTroopRoster())
			{
				if (item.Character != null && item.Character.IsHero && item.Character.HeroObject != mainHero && item.Character.HeroObject != _knight && !item.Character.HeroObject.IsWounded && !list.Contains(item.Character.HeroObject))
				{
					list.Add(item.Character.HeroObject);
				}
			}
		}
		int num = 0;
		foreach (Hero item2 in list.Take(5))
		{
			Vec2 vec2 = _c + Dir(_a0 + Rad(60 + num * 50)) * 2.8f;
			num++;
			Agent agent2 = Man(item2.CharacterObject, vec2, _c - vec2, !Cfg.S.CampInArmour, _team);
			if (agent2 != null)
			{
				_heroes.Add(agent2);
				try
				{
					agent2.SetMortalityState(Agent.MortalityState.Invulnerable);
				}
				catch
				{
				}
				Seat(agent2, SitPose);
			}
		}
		List<CharacterObject> list2 = new List<CharacterObject>();
		MobileParty[] array2 = new MobileParty[2]
		{
			(_knight == null) ? null : _knight.PartyBelongedTo,
			MobileParty.MainParty
		};
		foreach (MobileParty mobileParty2 in array2)
		{
			if (mobileParty2 == null)
			{
				continue;
			}
			int num2 = 0;
			int num3 = ((mobileParty2 != MobileParty.MainParty || Solo) ? Cfg.S.CampMen : 4);
			foreach (TroopRosterElement item3 in from x in mobileParty2.MemberRoster.GetTroopRoster()
				where x.Character != null && !x.Character.IsHero
				orderby MBRandom.RandomFloat
				select x)
			{
				for (int k = 0; k < Math.Min(item3.Number - item3.WoundedNumber, 3); k++)
				{
					if (num2 >= num3)
					{
						break;
					}
					list2.Add(item3.Character);
					num2++;
				}
			}
		}
		list2 = list2.Take(Math.Max(0, Cfg.S.CampMen)).ToList();
		int num4 = 0;
		int num5 = 0;
		int num6 = 0;
		int num7 = 0;
		Vec2 vec3 = _c + Dir(_a0 - Rad(80f)) * ((!Solo) ? 9f : 7f);
		foreach (CharacterObject item4 in list2)
		{
			if (num7 < 1)
			{
				Vec2 vec4 = _postAt + _postFace * 1.5f;
				num7++;
				Agent agent3 = Man(item4, vec4, vec4 - _c, civilian: false, _team);
				if (agent3 != null)
				{
					_men.Add(agent3);
					Seat(agent3, null);
				}
			}
			else if (num4 < 6)
			{
				Vec2 vec5 = _c + Dir(_a0 + Rad(20 + num4 * 55)) * 4.4f;
				num4++;
				Agent agent3 = Man(item4, vec5, _c - vec5, civilian: true, _team);
				if (agent3 != null)
				{
					_men.Add(agent3);
					Seat(agent3, SitPose);
				}
			}
			else if (num5 < 2)
			{
				Vec2 vec6 = vec3 + Dir(_a0 + Rad(num5 * 180)) * 1.6f;
				num5++;
				Agent agent3 = Man(item4, vec6, vec3 - vec6, civilian: true, _team);
				if (agent3 != null)
				{
					_men.Add(agent3);
					Seat(agent3, null);
				}
			}
			else
			{
				Vec2 at = _c + Dir(_a0 + (float)Math.PI + Rad(-55 + num6 * 22)) * ((!Solo) ? 7.2f : 5.6f);
				num6++;
				Agent agent3 = Man(item4, at, Dir(_a0 + Rad(num6 * 40)), civilian: true, _team);
				if (agent3 != null)
				{
					_men.Add(agent3);
					Seat(agent3, SleepPose);
				}
			}
		}
	}

	private void Seat(Agent a, string pose)
	{
		try
		{
			_seat[a] = a.Position;
			_rest[a] = pose;
			if (pose != null)
			{
				_pose[a] = pose;
			}
			else
			{
				_pose.Remove(a);
			}
			a.SetIsAIPaused(isPaused: true);
			if (pose != null)
			{
				string text = SceneCast.SetFor(pose);
				if (text != null && !_inSet.Contains(a))
				{
					if (!SceneCast.UseSet(a, text))
					{
						// No set change during a conversation: skip the pose rather than play a
						// clip the agent's own set lacks.
						return;
					}
					_inSet.Add(a);
				}
				SceneCast.Act(a, pose);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("camp seat: " + ex.Message);
		}
	}

	private void Unseat(Agent a)
	{
		try
		{
			_pose.Remove(a);
			if (_inSet.Remove(a))
			{
				SceneCast.OwnSet(a);
			}
			a.SetIsAIPaused(isPaused: false);
			SceneCast.Act(a, "act_none");
		}
		catch
		{
		}
	}

	private void GoBack(Agent a)
	{
		if (a == null || !a.IsActive() || !_seat.TryGetValue(a, out var value))
		{
			return;
		}
		try
		{
			a.SetIsAIPaused(isPaused: false);
			WorldPosition position = new WorldPosition(base.Mission.Scene, value);
			a.SetScriptedPosition(ref position, addHumanLikeDelay: false);
			_returning.Add(a);
		}
		catch
		{
		}
	}

	public override void OnMissionTick(float dt)
	{
		SceneCast.Flush();
		if (!_ready || _ended)
		{
			return;
		}
		_t += dt;
		try
		{
			Agent mainAgent = base.Mission.MainAgent;
			if (_downAt > 0f)
			{
				if (_t > _downAt)
				{
					_ended = true;
					base.Mission.EndMission();
				}
				return;
			}
			if (_t > 3f && _then != null && !_thenDone)
			{
				_thenDone = true;
				Action<Mission> then = _then;
				try
				{
					then(base.Mission);
				}
				catch (Exception ex)
				{
					Cfg.Log("camp then: " + ex.Message);
				}
			}
			Hold(dt);
			if (mainAgent == null || !mainAgent.IsActive())
			{
				return;
			}
			if (!_approached && _t > 6f && !Talking())
			{
				Approach();
			}
			if (!_alarm)
			{
				DutyTick(mainAgent, dt);
				if (_t > _banterAt && !Talking())
				{
					_banterAt = _t + Math.Max(60f, Cfg.S.CampBanterSeconds) * (0.8f + MBRandom.RandomFloat * 0.4f);
					Banter();
				}
				if (_t > _barkAt)
				{
					_barkAt = _t + 70f + MBRandom.RandomFloat * 50f;
					Bark();
				}
				if (_eventAt > 0f && _t > _eventAt && !Talking())
				{
					_eventAt = -1f;
					Event();
				}
			}
			EventTick(mainAgent, dt);
			TalkKey();
		}
		catch (Exception ex2)
		{
			Cfg.Log("camp tick: " + ex2.Message);
		}
	}

	private static bool Talking()
	{
		try
		{
			return Campaign.Current.ConversationManager != null && Campaign.Current.ConversationManager.IsConversationInProgress;
		}
		catch
		{
			return false;
		}
	}

	private void Picket(float dt)
	{
		if ((_picketT += dt) < 0.5f || _picket.Count == 0)
		{
			return;
		}
		_picketT = 0f;
		foreach (KeyValuePair<Agent, Vec3> item in _picket.ToList())
		{
			Agent key = item.Key;
			if (key == null || !key.IsActive())
			{
				_picket.Remove(key);
				continue;
			}
			try
			{
				if (key.RiderAgent != null)
				{
					if (_ridden.Add(key))
					{
						try
						{
							key.SetMaximumSpeedLimit(-1f, isMultiplier: false);
							key.SetIsAIPaused(isPaused: false);
						}
						catch
						{
						}
					}
				}
				else if (_ridden.Remove(key))
				{
					_picket[key] = key.Position;
					try
					{
						key.SetMaximumSpeedLimit(0f, isMultiplier: false);
						key.SetIsAIPaused(isPaused: true);
					}
					catch
					{
					}
				}
				else if (key.Position.AsVec2.Distance(item.Value.AsVec2) > 1.5f)
				{
					key.TeleportToPosition(item.Value);
					try
					{
						key.SetIsAIPaused(isPaused: true);
					}
					catch
					{
					}
				}
			}
			catch
			{
			}
		}
	}

	private void Hold(float dt)
	{
		Picket(dt);
		foreach (Agent item in _returning.ToList())
		{
			if (item == null || !item.IsActive() || !_seat.TryGetValue(item, out var value))
			{
				_returning.Remove(item);
			}
			else if (item.Position.AsVec2.Distance(value.AsVec2) < 0.9f)
			{
				_returning.Remove(item);
				try
				{
					item.DisableScriptedMovement();
				}
				catch
				{
				}
				if (item != _k && item != _stranger)
				{
					_rest.TryGetValue(item, out var value2);
					Vec3 position = item.Position;
					Seat(item, value2);
					_seat[item] = position;
				}
			}
		}
		if ((_poseT += dt) < 4f || _alarm)
		{
			return;
		}
		_poseT = 0f;
		foreach (KeyValuePair<Agent, string> item2 in _pose.ToList())
		{
			Agent key = item2.Key;
			if (key == null || !key.IsActive() || _returning.Contains(key))
			{
				continue;
			}
			try
			{
				if (key.GetCurrentAction(0) != ActionIndexCache.Create(item2.Value))
				{
					SceneCast.Act(key, item2.Value);
				}
			}
			catch
			{
			}
		}
		if (_k == null || !_k.IsActive() || base.Mission.MainAgent == null || _returning.Contains(_k) || Talking())
		{
			return;
		}
		try
		{
			_k.SetLookAgent(base.Mission.MainAgent);
		}
		catch
		{
		}
	}

	private void Approach()
	{
		_approached = true;
		if (Solo)
		{
			Hero hero = (from a in _heroes
				where a.IsActive()
				select (a.Character as CharacterObject)?.HeroObject into x
				where x != null
				orderby x.GetRelationWithPlayer() descending
				select x).FirstOrDefault();
			if (hero != null && !Aii.Approach(hero, string.Concat("You've made camp for the night with ", Hero.MainHero.Name, " near ", _where, ": a fire, the horses picketed, the dark coming down. Sit at the fire with them and talk as companions do on the road - the day, the road ahead, yourselves. Unhurried.")))
			{
				SceneCast.Say(string.Concat(hero.Name, " sits down across the fire from you."), hero);
			}
			Cfg.Say("Walk up to a task and press " + Cfg.S.CampDutyKey + ": your horse, your gear, the watch." + ((!Aii.Present || hero == null) ? string.Empty : (" Press " + ((!Cfg.S.RoadTalkNeedsAlt) ? string.Empty : "Alt+") + Cfg.S.RoadTalkKey + " to speak.")) + " Hold Tab to sleep.");
		}
		else
		{
			string text = _duties.FirstOrDefault((Duty x) => x.Id == _r.Ordered)?.Ask;
			List<string> list = (from a in _heroes
				where a.IsActive() && a.Character != null
				select a.Character.Name.ToString()).ToList();
			if (!Aii.Approach(_knight, string.Concat("Your company has made camp for the night near ", _where, ". The fire is lit, the horses picketed, the cook-pot on. You sit at the fire with your squire ", Hero.MainHero.Name, (list.Count <= 0) ? string.Empty : (" (" + string.Join(", ", list) + " sit with you)"), ", the day's riding done. Talk with them as you would - the road, the realm, knighthood, your own past, what you've seen in them - in your own manner and mood. Unhurried.", (text == null) ? string.Empty : (" Before they sleep, tell your squire to " + text + " - a squire's duty."), (!Squire.I.IsMentor(_knight)) ? string.Empty : (" What you know of their progress: " + Knighting.I.Context()))))
			{
				SceneCast.Say(string.Concat(_knight.Name, " sits down by the fire.", (text == null) ? string.Empty : (" \"Before you sleep - " + text + ".\"")), _knight);
			}
			Cfg.Say("Walk up to a task and press " + Cfg.S.CampDutyKey + ": his horse, his arms, the watch." + ((!Aii.Present) ? " Hold Tab to sleep." : (" Press " + ((!Cfg.S.RoadTalkNeedsAlt) ? string.Empty : "Alt+") + Cfg.S.RoadTalkKey + " to speak. Hold Tab to sleep.")));
		}
	}

	private bool KeyUp(string name)
	{
		InputKey result;
		return Enum.TryParse<InputKey>((name ?? string.Empty).Trim(), ignoreCase: true, out result) && result != InputKey.Invalid && Input.IsKeyReleased(result);
	}

	private void DutyTick(Agent me, float dt)
	{
		if (me.MountAgent != null)
		{
			return;
		}
		Vec3 position = me.Position;
		if (_doing != null)
		{
			Vec3 v = _doing.At();
			if (!v.IsValid || position.Distance(v) > 3.2f)
			{
				Cfg.Say("You leave it half done.");
				if (_doing.Id == "arms")
				{
					SceneCast.Act(me, "act_none");
				}
				_doing = null;
				return;
			}
			_doing.Prog += dt;
			if (_doing.Prog >= _doing.Need)
			{
				_doing.Finished = true;
				_r.Duties.Add(_doing.Id);
				Cfg.Say(_doing.Done + ((!(_doing.Id == _r.Ordered)) ? string.Empty : " As he asked."));
				if (_doing.Id == "arms")
				{
					SceneCast.Act(me, "act_none");
				}
				if (_doing.Id == "watch" && _eventAt < 0f && _r.Event == null && MBRandom.RandomFloat < 0.35f)
				{
					_eventAt = _t + 2f;
				}
				_doing = null;
			}
			return;
		}
		Duty duty = null;
		float num = 2.6f;
		foreach (Duty duty2 in _duties)
		{
			if (duty2.Finished)
			{
				continue;
			}
			Vec3 v2 = duty2.At();
			if (v2.IsValid)
			{
				float num2 = position.Distance(v2);
				if (num2 < num)
				{
					num = num2;
					duty = duty2;
				}
				if (num2 > 5f)
				{
					duty2.Hinted = false;
				}
			}
		}
		if (duty == null)
		{
			return;
		}
		if (!duty.Hinted)
		{
			duty.Hinted = true;
			Cfg.Say("Press " + Cfg.S.CampDutyKey + ": " + duty.Hint + ".");
		}
		if (!KeyUp(Cfg.S.CampDutyKey))
		{
			return;
		}
		_doing = duty;
		Cfg.Say(duty.Start);
		if (duty.Id == "arms")
		{
			SceneCast.Act(me, SitPose);
		}
		if (!(duty.Id == "watch"))
		{
			return;
		}
		try
		{
			me.LookDirection = new Vec3(_postFace.x, _postFace.y);
		}
		catch
		{
		}
	}

	private void Banter()
	{
		List<Agent> list = new List<Agent>();
		if (_k != null && _k.IsActive() && !_returning.Contains(_k))
		{
			list.Add(_k);
		}
		list.AddRange(_heroes.Where((Agent a) => a.IsActive() && !_returning.Contains(a)));
		if (Aii.Present && list.Count >= 2)
		{
			Agent a2 = list[MBRandom.RandomInt(list.Count)];
			List<Agent> list2 = list.Where((Agent x) => x != a2).ToList();
			Agent agent = list2[MBRandom.RandomInt(list2.Count)];
			Hero hero = (a2.Character as CharacterObject)?.HeroObject;
			Hero hero2 = (agent.Character as CharacterObject)?.HeroObject;
			if (hero != null && hero2 != null)
			{
				bool flag = Aii.NpcTalk(hero, hero2, "Night at the camp fire near " + _where + ", after a day on the road. Talk as people do at a fire: a story, a jest at each other's expense, the road ahead, an old fight, home, or gossip about the great lords. A few lines each, unhurried.");
				Cfg.Log(string.Concat("Camp: ", hero.Name, " and ", hero2.Name, " talk by the fire", (!flag) ? " (AI Influence didn't take it)." : "."));
			}
		}
	}

	private void Bark()
	{
		if (_men.Count != 0)
		{
			SceneCast.Say(Barks[MBRandom.RandomInt(Barks.Length)], null, 3500);
		}
	}

	private void TalkKey()
	{
		if (_typing || (_keyWait -= 0.016f) > 0f || !Aii.Present || _knight == null || !Enum.TryParse<InputKey>((Cfg.S.RoadTalkKey ?? "T").Trim(), ignoreCase: true, out var result) || result == InputKey.Invalid || !Input.IsKeyReleased(result) || (Cfg.S.RoadTalkNeedsAlt && !Input.IsKeyDown(InputKey.LeftAlt) && !Input.IsKeyDown(InputKey.RightAlt)))
		{
			return;
		}
		_keyWait = 1f;
		_typing = true;
		InformationManager.ShowTextInquiry(new TextInquiryData("Say at the fire", string.Empty, isAffirmativeOptionShown: true, isNegativeOptionShown: true, "Speak", "Never mind", delegate(string txt)
		{
			_typing = false;
			if (!string.IsNullOrWhiteSpace(txt))
			{
				if (!Aii.SayAsPlayer(txt))
				{
					Cfg.Say(string.Concat(Hero.MainHero.Name, ": ", txt));
					Aii.Approach(_knight, string.Concat("At the camp fire your squire ", Hero.MainHero.Name, " says to you: \"", txt.Replace("\"", "'"), "\" Answer them."));
				}
			}
		}, delegate
		{
			_typing = false;
		}, shouldInputBeObfuscated: false, null, string.Empty, string.Empty), pauseGameActiveState: true);
	}

	private void Event()
	{
		List<string> list = new List<string>();
		list.Add("ambush");
		list.Add("deserter");
		List<string> list2 = list;
		if (Aii.Present && Stranger() != null)
		{
			list2.Add("stranger");
		}
		string text = list2[MBRandom.RandomInt(list2.Count)];
		if (text == "deserter" && _men.Count((Agent a) => a.IsActive() && _pose.ContainsKey(a)) == 0)
		{
			text = "ambush";
		}
		_r.Event = text;
		Cfg.Log("Camp event: " + text);
		if (text == "ambush")
		{
			Ambush();
		}
		else if (text == "deserter")
		{
			Desert();
		}
		else
		{
			Visit();
		}
	}

	private void Ambush()
	{
		Clan clan = null;
		try
		{
			clan = Company.OutlawClan(World.HereOrNearest());
		}
		catch
		{
		}
		CharacterObject characterObject = clan?.BasicTroop;
		if (characterObject == null)
		{
			characterObject = MBObjectManager.Instance.GetObject<CharacterObject>("looter");
		}
		if (characterObject == null)
		{
			_r.Event = null;
			return;
		}
		_foes = base.Mission.Teams.Add(BattleSideEnum.Attacker, 4282001954u, 4279900698u, null, isPlayerGeneral: false);
		int num = ((!Solo) ? Math.Max(3, Math.Min(8, 2 + _men.Count / 3)) : Math.Max(2, Math.Min(6, 2 + (_men.Count + _heroes.Count) / 3)));
		float num2 = _a0 + (float)Math.PI + Rad(MBRandom.RandomFloat * 80f - 40f);
		Vec2 vec = _c + Dir(num2) * 27f;
		Vec2 vec2 = Dir(num2 + 1.5708f);
		for (int i = 0; i < num; i++)
		{
			Vec2 vec3 = vec + vec2 * (((float)i - (float)num / 2f) * 2f);
			Agent agent = Man(characterObject, vec3, _c - vec3, civilian: false, _foes);
			if (agent != null)
			{
				_foesList.Add(agent);
				try
				{
					agent.SetWatchState(Agent.WatchState.Alarmed);
					agent.WieldInitialWeapons();
				}
				catch
				{
				}
			}
		}
		if (_foesList.Count == 0)
		{
			_r.Event = null;
			return;
		}
		_alarm = true;
		_doing = null;
		foreach (Agent item in from x in _men.Concat(_heroes).Concat(new Agent[1] { _k })
			where x?.IsActive() ?? false
			select x)
		{
			_returning.Remove(item);
			try
			{
				item.DisableScriptedMovement();
			}
			catch
			{
			}
			Unseat(item);
			try
			{
				item.SetWatchState(Agent.WatchState.Alarmed);
				item.WieldInitialWeapons();
			}
			catch
			{
			}
		}
		try
		{
			base.Mission.MainAgent.WieldInitialWeapons();
		}
		catch
		{
		}
		SceneCast.Say("Shouts at the edge of the dark! " + ((clan == null) ? "Outlaws" : clan.Name.ToString()) + " come at the camp out of the night!", null, 5000);
		Cfg.Log(string.Concat("Camp ambush: ", _foesList.Count, " ", characterObject.Name, (clan == null) ? string.Empty : string.Concat(" (", clan.Name, ")")));
	}

	private void Desert()
	{
		List<Agent> list = _men.Where((Agent a) => a.IsActive() && _pose.ContainsKey(a)).ToList();
		if (list.Count == 0)
		{
			_r.Event = null;
			return;
		}
		_deserter = list[MBRandom.RandomInt(list.Count)];
		_desT = 0f;
		_r.Deserter = (_deserter.Character as CharacterObject)?.StringId;
		Unseat(_deserter);
		Vec2 p = _c + Dir(_a0 + Rad(MBRandom.RandomFloat * 120f - 60f)) * 50f;
		try
		{
			WorldPosition position = new WorldPosition(base.Mission.Scene, new Vec3(p.x, p.y, GroundAt(p)));
			_deserter.SetScriptedPosition(ref position, addHumanLikeDelay: false);
		}
		catch
		{
		}
		SceneCast.Say("At the edge of the firelight one of the men shoulders his pack and slips off into the dark.", null, 5000);
	}

	private Hero Stranger()
	{
		try
		{
			Vec2 pos = World.HereOrNearest()?.GetPosition2D ?? MobileParty.MainParty.GetPosition2D;
			return (from h in (from h in Hero.AllAliveHeroes
					where h.Occupation == Occupation.Wanderer && h.PartyBelongedTo == null && !h.IsPrisoner && h.CompanionOf == null && h.CurrentSettlement != null && h.Age >= 16f && !LoreFigure(h)
					orderby h.CurrentSettlement.GetPosition2D.DistanceSquared(pos)
					select h).Take(6)
				orderby MBRandom.RandomFloat
				select h).FirstOrDefault();
		}
		catch
		{
			return null;
		}
	}

	// Realm of Thrones makes some lore characters wanderers (Samwell Tarly, for one). They should
	// not wander into a night camp as nameless travellers: leave out anyone on the knight lists,
	// which name the lore characters, and anyone who belongs to a clan.
	private static bool LoreFigure(Hero h)
	{
		try
		{
			if (h.Clan != null)
			{
				return true;
			}
			if (W.NameListed(h, Cfg.S.AlwaysKnightNames) || W.NameListed(h, Cfg.S.NotKnightNames))
			{
				return true;
			}
			// Also catch names with an epithet, such as "Samwell Tarly the Prophet".
			string text = ((h.Name == null) ? string.Empty : h.Name.ToString());
			foreach (string item in ((Cfg.S.AlwaysKnightNames ?? string.Empty) + "," + (Cfg.S.NotKnightNames ?? string.Empty)).Split(','))
			{
				string text2 = item.Trim();
				if (text2.Length > 0 && text.StartsWith(text2 + " ", StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
		}
		catch
		{
		}
		return false;
	}

	private void Visit()
	{
		Hero hero = Stranger();
		if (hero == null)
		{
			_r.Event = null;
			return;
		}
		Vec2 vec = _c + Dir(_a0 + Rad(MBRandom.RandomFloat * 90f - 45f)) * 26f;
		_stranger = Man(hero.CharacterObject, vec, _c - vec, civilian: false, _team);
		if (_stranger == null)
		{
			_r.Event = null;
			return;
		}
		_r.Stranger = hero;
		_strangerArrived = false;
		_strT = _t;
		Vec2 p = _c + Dir(_a0 + Rad(40f)) * 3.4f;
		_seat[_stranger] = new Vec3(p.x, p.y, GroundAt(p));
		try
		{
			_stranger.SetMortalityState(Agent.MortalityState.Invulnerable);
			WorldPosition position = new WorldPosition(base.Mission.Scene, _seat[_stranger]);
			_stranger.SetScriptedPosition(ref position, addHumanLikeDelay: false);
		}
		catch
		{
		}
		SceneCast.Say("Someone is coming in out of the dark toward the fire, hands open and away from the sword.", null, 5000);
	}

	private void EventTick(Agent me, float dt)
	{
		if (_foesList.Count > 0 && _fightOverAt < 0f && _foesList.All((Agent a) => !a.IsActive()))
		{
			_fightOverAt = _t + 3f;
			_r.Won = true;
		}
		if (_fightOverAt > 0f && _t > _fightOverAt)
		{
			_fightOverAt = float.MaxValue;
			_alarm = false;
			_r.Fought = _r.Fought || _r.Kills > 0 || me.Position.AsVec2.Distance(_c) < 18f;
			foreach (Agent item in from x in _men.Concat(_heroes).Concat(new Agent[1] { _k })
				where x?.IsActive() ?? false
				select x)
			{
				try
				{
					item.SetWatchState(Agent.WatchState.Patrolling);
				}
				catch
				{
				}
				GoBack(item);
			}
			SceneCast.Say((_knight == null) ? "The dark is quiet again." : string.Concat(_knight.Name, " wipes his blade. \"Double the watch. And someone see to the wounded.\""), _knight, 5000);
			if (_knight != null)
			{
				Aii.Approach(_knight, "Outlaws just fell on your camp in the dark and were beaten off" + ((_r.Kills <= 0) ? string.Empty : string.Concat("; your squire ", Hero.MainHero.Name, " cut down ", _r.Kills, " of them")) + ". Speak to your squire about it, as you would after a fight.");
			}
		}
		if (_deserter != null)
		{
			_desT += dt;
			if (!_deserter.IsActive())
			{
				_deserter = null;
				return;
			}
			float num = me.Position.Distance(_deserter.Position);
			if (!_r.Caught && num < 3f)
			{
				if (KeyUp(Cfg.S.CampDutyKey) || num < 1.6f)
				{
					_r.Caught = true;
					GoBack(_deserter);
					SceneCast.Say("You catch him by the pack strap. He goes back to the fire without a word, and doesn't meet anyone's eye.", null, 5000);
					_deserter = null;
					return;
				}
			}
			else if (!_r.Caught && _desT > 4f && _desT < 5f)
			{
				Cfg.Say("Go after him - get close and press " + Cfg.S.CampDutyKey + ".");
			}
			if (!_r.Caught && (_deserter.Position.AsVec2.Distance(_c) > 42f || _desT > 70f))
			{
				try
				{
					_deserter.FadeOut(hideInstantly: false, hideMount: true);
				}
				catch
				{
				}
				_deserter = null;
				Cfg.Say("He's gone into the dark.");
			}
		}
		if (_stranger == null || _strangerArrived || !_stranger.IsActive())
		{
			return;
		}
		_seat.TryGetValue(_stranger, out var value);
		if (_stranger.Position.AsVec2.Distance(value.AsVec2) < 1.2f || _t - _strT > 40f)
		{
			_strangerArrived = true;
			try
			{
				_stranger.DisableScriptedMovement();
				_stranger.SetLookAgent(me);
			}
			catch
			{
			}
			Hero stranger = _r.Stranger;
			if (!Aii.Approach(stranger, string.Concat("It is night on the road near ", _where, ". You saw a camp fire - ", (_knight == null) ? "a traveller's camp" : string.Concat("the camp of ", _knight.Name, "'s company"), " - and walked in to ask to share the fire and the warmth for a night. You come to ", Hero.MainHero.Name, ", the squire. Be yourself; say who you are, if you like, and why you're on the road at night.")))
			{
				SceneCast.Say(string.Concat(stranger.Name, ": \"A fire's a fine thing on a night like this. Mind if I sit?\""), stranger);
			}
		}
	}

	public override void OnAgentRemoved(Agent affected, Agent affector, AgentState state, KillingBlow blow)
	{
		base.OnAgentRemoved(affected, affector, state, blow);
		try
		{
			if (affected != null)
			{
				if (affected == base.Mission.MainAgent && (state == AgentState.Killed || state == AgentState.Unconscious))
				{
					_r.Down = true;
					_downAt = _t + 4f;
					SceneCast.Say("The world goes dark.");
				}
				else if (_foes != null && affected.Team == _foes && affector != null && affector == base.Mission.MainAgent)
				{
					_r.Kills++;
					_r.Fought = true;
				}
			}
		}
		catch
		{
		}
	}

	protected override void OnEndMission()
	{
		base.OnEndMission();
		SceneCast.ClearHeld();
		_r.Seconds = _t;
		_ended = true;
		if (_doing != null && _doing.Prog > _doing.Need * 0.7f)
		{
			_r.Duties.Add(_doing.Id);
		}
		if (_foesList.Count > 0 && !_r.Won && !_r.Down)
		{
			_r.Won = _foesList.All((Agent a) => !a.IsActive());
		}
		CampReport r = _r;
		Later.Run(delegate
		{
			CampNight.I?.After(r);
		});
	}
}
