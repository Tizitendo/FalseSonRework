using BepInEx;
using EntityStates;
using EntityStates.AffixVoid;
using EntityStates.Destructible;
using EntityStates.FalseSonBoss;
using EntityStates.PrimeMeridian;
using EntityStates.VagrantMonster;
using HG;
using HG.GeneralSerializer;
using Logger;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using On.EntityStates.MeridianEvent;
using R2API;
using R2API.Utils;
using Rewired.Utils;
using RiskOfOptions.Components.ColorPicker;
using RoR2;
using RoR2.CharacterAI;
using RoR2.Projectile;
using RoR2.Skills;
using System;
using System.Linq.Expressions;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;
using static UnityEngine.Color;
using static UnityEngine.SendMouseEvents;
using static UnityEngine.UI.Image;

namespace FalseSonRework;
[BepInPlugin(PluginGUID, PluginName, PluginVersion)]

public class FalseSonRework : BaseUnityPlugin
{
    public const string PluginGUID = PluginAuthor + "." + PluginName;
    public const string PluginAuthor = "Onyx";
    public const string PluginName = "FalseSonRework";
    public const string PluginVersion = "1.0.0";

	public void Awake()
    {
        Log.Init(Logger);
        adjust_boss_ai();
        adjust_misc();
		SkillStealBuff.HandleBuff();

		void adjust_boss_ai() {
			GameObject phase1Boss = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/FalseSonBossMaster.prefab").WaitForCompletion();
			RoR2.CharacterAI.AISkillDriver[] components = phase1Boss.GetComponents<RoR2.CharacterAI.AISkillDriver>();
			foreach (RoR2.CharacterAI.AISkillDriver component in components)
			{
				component.driverUpdateTimerOverride = -1;
				if (component.customName.Equals("Sprint After Target"))
                {
                    component.shouldSprint = false;
					component.selectionRequiresTargetLoS = false;
				}
                if (component.customName.Equals("TaintedOffering"))
				{
                    component.minDistance = 40; //0
				}
			}
			phase1Boss.GetComponent<BaseAI>().enemySearch.filterByLoS = false;

			//replace dash with jump dash
			SkillDef basephase1dash = Addressables.LoadAssetAsync<SkillDef>("RoR2/DLC2/FalseSonBoss/FalseSonBossCorruptedPaths.asset").WaitForCompletion();
			basephase1dash.activationState = new SerializableEntityStateType(typeof(Phase1Jump));
			basephase1dash.baseRechargeInterval = 12; //4

			//slow lunar spikes
			SkillDef phase1LunarSpikes = Addressables.LoadAssetAsync<SkillDef>("RoR2/DLC2/FalseSonBoss/FalseSonBossTaintedOffering.asset").WaitForCompletion();
			GameObject LunarSpikePrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/LunarSpikeBoss.prefab").WaitForCompletion();
            ProjectileSimple LunarSpikeController = LunarSpikePrefab.GetComponent<ProjectileSimple>();
            LunarSpikeController.desiredForwardSpeed = 50; //65

            // reduce pillar lifespans
			GameObject fissurePillar = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/FalseSonFissurePillar.prefab").WaitForCompletion();
			ProjectileSimple fissurePillarController = fissurePillar.GetComponent<ProjectileSimple>();
            fissurePillarController.lifetime = 6f; //7.5

			// fix false son moving slow when tryin to jump phase 2
			GameObject phase2FS = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/FalseSonBossLunarShardMaster.prefab").WaitForCompletion();
			foreach (RoR2.CharacterAI.AISkillDriver component in phase2FS.GetComponents<RoR2.CharacterAI.AISkillDriver>())
			{
				component.driverUpdateTimerOverride = -1;
				if (component.customName.Equals("LunarGaze"))
				{
                    component.moveInputScale = 1;
				}
				if (component.customName.Equals("Sprint After Target"))
				{
					component.selectionRequiresTargetLoS = false;
				}
				if (component.customName.Equals("LunarGaze"))
				{
					component.minDistance = 0;
				}
			}
			phase2FS.GetComponent<BaseAI>().enemySearch.filterByLoS = false;

			// replace phase 2 jump
			SkillDef phase2jump = Addressables.LoadAssetAsync<SkillDef>("RoR2/DLC2/FalseSonBoss/FalseSonBossLunarGaze.asset").WaitForCompletion();
			phase2jump.activationState = new SerializableEntityStateType(typeof(Phase2Laser));

			// Phase 3
			//GameObject devastatorOrb = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/PrimeDevastatorProjectile.prefab").WaitForCompletion();
			//devastatorOrb.GetComponent<DestroyOnTimer>().duration = 10;
			////devastatorOrb.GetComponent<ProjectileOwnerOrbiter>().degreesPerSecond = 60;
			//devastatorOrb.GetComponent<PrimeDevastatorProjectileController>().expansionSpeed = 2;

			SkillDef phase3jump = Addressables.LoadAssetAsync<SkillDef>("RoR2/DLC2/FalseSonBoss/FalseSonBossLunarGazePlus.asset").WaitForCompletion();
			phase3jump.activationState = new SerializableEntityStateType(typeof(Phase3Jump));
			phase3jump.activationStateMachineName = "Body";

			SkillDef phase3Devastator = Addressables.LoadAssetAsync<SkillDef>("RoR2/DLC2/FalseSonBoss/FalseSonBossPrimeDevastator.asset").WaitForCompletion();
			phase3Devastator.activationState = new SerializableEntityStateType(typeof(Phase3Devastator));

			GameObject phase3FS = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/FalseSonBossLunarShardBrokenMaster.prefab").WaitForCompletion();
			foreach (RoR2.CharacterAI.AISkillDriver component in phase3FS.GetComponents<RoR2.CharacterAI.AISkillDriver>())
			{
				if (component.customName.Equals("LunarGazePlus"))
				{
					component.driverUpdateTimerOverride = 2;
				}
				if (component.customName.Equals("PrimeDevastator"))
				{
					component.movementType = AISkillDriver.MovementType.ChaseMoveTarget;
				}
				if (component.customName.Equals("Lunar Rain"))
				{
					component.movementType = AISkillDriver.MovementType.Stop;
				}
			}

			// give phase 3 gilded equip if aurie is present
			phase3FS.AddComponent<GildIfAurie>();

			//load fs survivor sounds
			GameObject FSSurvBody = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSon/FalseSonBody.prefab").WaitForCompletion();
			CopyComponent(FSSurvBody.GetComponent<AkBank>(), phase1Boss);

			// fs body
			change_body_stats(Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/FalseSonBossBody.prefab").WaitForCompletion());
			change_body_stats(Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/FalseSonBossBodyLunarShard.prefab").WaitForCompletion());
			change_body_stats(Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/FalseSonBossBodyBrokenLunarShard.prefab").WaitForCompletion());
			void change_body_stats(GameObject falseSonBody) {
				falseSonBody.GetComponent<CharacterBody>().bodyFlags |= CharacterBody.BodyFlags.ImmuneToExecutes;
				falseSonBody.GetComponent<CharacterDirection>().turnSpeed = 500;
			}
		}

        void adjust_misc() {
            GameObject rainCrystal = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/LunarRain.prefab").WaitForCompletion();
            TeamComponent team = rainCrystal.GetComponent<TeamComponent>();
            team._teamIndex = TeamIndex.Monster;
            BoxCollider hurtbox = rainCrystal.transform.Find("Hurtbox").GetComponent<BoxCollider>();
            hurtbox.size = new Vector3(5f, 6f, 16f);

            rainCrystal.GetComponent<CharacterDeathBehavior>().deathState = new SerializableEntityStateType(typeof(LunarRainDeath));
            CharacterBody crystalbody = rainCrystal.GetComponent<CharacterBody>();
            crystalbody.baseDamage = 100;
            crystalbody.bodyFlags |= CharacterBody.BodyFlags.UsesAmbientLevel;

			GameObject laserPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/LunarGazeFireLaser.prefab").WaitForCompletion();
			GameObject laserPlusPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/LunarGazePlusFireLaser.prefab").WaitForCompletion();
			LineRenderer laserPlusline = laserPlusPrefab.GetComponent<LineRenderer>();
			LineRenderer laserline = laserPrefab.GetComponent<LineRenderer>();
			laserline.material = laserPlusline.material;
			laserPlusline.endColor = Color.white;
			laserPlusline.startColor = Color.white;
			laserline.endColor = Color.white;
			laserline.startColor = Color.white;

			laserPlusPrefab = laserPlusPrefab.transform.Find("LaserTitan 3 (1)").gameObject;
			laserPrefab = laserPrefab.transform.Find("LaserTitan 3 (1)").gameObject;
			laserPlusline = laserPlusPrefab.GetComponent<LineRenderer>();
			laserline = laserPrefab.GetComponent<LineRenderer>();
			laserPlusline.material = laserline.material;
			laserPlusline.endColor = Color.red;
			laserPlusline.startColor = Color.red;

			laserPlusPrefab = laserPlusPrefab.transform.Find("LaserTitan 3 (2)").gameObject;
			laserPrefab = laserPrefab.transform.Find("LaserTitan 3 (2)").gameObject;
			laserPlusline = laserPlusPrefab.GetComponent<LineRenderer>();
			laserline = laserPrefab.GetComponent<LineRenderer>();
			laserPlusline.endColor = Color.red;
			laserPlusline.startColor = Color.red;

			GameObject PMLeavePortal = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/PM DestinationPortal.prefab").WaitForCompletion();
			PMLeavePortal.GetComponent<ConvertPlayerMoneyToExperience>().enabled = false;

			//GameObject GiantSon = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/meridian/Assets/PMHead.prefab").WaitForCompletion();
			//GiantSon.AddComponent<GildIfAurie>();
		}

		On.RoR2.Projectile.ProjectileImpactExplosion.OnProjectileImpact += (orig, self, impactInfo) =>
		{
			if (self.name != "PrimeDevastatorProjectile(Clone)")
			{
				orig(self, impactInfo);
				return;
			}
			if(impactInfo.collider == null) {
				return;
			}
			HurtBox hurtbox = impactInfo.collider.gameObject.GetComponent<HurtBox>();
			if (hurtbox == null) {
				TeamComponent team = impactInfo.collider.gameObject.GetComponent<TeamComponent>();
				if(team == null) {
					orig(self, impactInfo);
					return;
				}
				if (team.teamIndex == TeamIndex.Player) {
					orig(self, impactInfo);
					return;
				}
				return;
			}
			if (hurtbox.teamIndex == TeamIndex.Player)
			{
				orig(self, impactInfo);
				return;
			}
		};

		On.EntityStates.FalseSonBoss.HeartSpawnState.OnEnter += (orig, self) =>
        {
            self.outer.SetNextState(new Phase1Spawn());
        };


        On.EntityStates.FalseSonBoss.TaintedOffering.FixedUpdate += (orig, self) =>
        {
			//orig(self);
			int spread = 9;
			if (self.stopwatch >= self.delayBeforeFiringProjectile && self.stopwatch - self.GetDeltaTime() < self.delayBeforeFiringProjectile)
            {
                Util.PlaySound("Play_falseson_skill2_lunarSpikes_impact", self.gameObject);
            }

			self.stopwatch += self.GetDeltaTime();
			self.characterDirection.moveVector = self.inputBank.aimDirection;
			if (self.stopwatch >= self.delayBeforeFiringProjectile && !self.firedProjectile)
			{
				self.firedProjectile = true;
				int halfspread = spread / 2;
				for (int num = 9; num > 0; num--)
				{
					switch (num)
					{
						case 9:
							self.projectileYawBonus = 0f;
							self.projectilePitchBonus = 0f;
							break;
						case 8:
							self.projectileYawBonus = -halfspread;
							self.projectilePitchBonus = -halfspread;
							break;
						case 7:
							self.projectileYawBonus = -halfspread;
							self.projectilePitchBonus = halfspread;
							break;
						case 6:
							self.projectileYawBonus = halfspread;
							self.projectilePitchBonus = -halfspread;
							break;
						case 5:
							self.projectileYawBonus = halfspread;
							self.projectilePitchBonus = halfspread;
							break;
						case 4:
							self.projectileYawBonus = 0f;
							self.projectilePitchBonus = spread;
							break;
						case 3:
							self.projectileYawBonus = 0f;
							self.projectilePitchBonus = -spread;
							break;
						case 2:
							self.projectileYawBonus = spread;
							self.projectilePitchBonus = 0f;
							break;
						case 1:
							self.projectileYawBonus = -spread;
							self.projectilePitchBonus = 0f;
							break;
					}
					self.FireProjectile();
				}
				self.DoFireEffects();
			}
			if (self.stopwatch >= self.baseDuration && self.isAuthority)
			{
				self.outer.SetNextStateToMain();
			}
		};

		// disable phase 2 golems
		On.RoR2.MeridianEventTriggerInteraction.HandleFSBFPhase2State += (orig, self) =>
		{
			orig(self);
			self.phase2CombatDirector.SetActive(false);
		};
		On.EntityStates.MeridianEvent.Phase2.OnExit += (orig, self) =>
		{
			self.meridianEventTriggerInteraction.isFinalPhase = true;
			self.KillAllMonsters();
		};

		//fix music timing
		On.EntityStates.MeridianEvent.Phase1.OnEnter += (orig, self) =>
		{
			orig(self);
			self.endStateDelay = 4f;
		};
		On.EntityStates.MeridianEvent.Phase2.OnEnter += (orig, self) =>
		{
			orig(self);
			self.endStateDelay = 2.5f;
		};

		On.EntityStates.FalseSonBoss.LunarRain.TryGeneratePositionsFromStage += (orig, self) =>
		{
			float offset = UnityEngine.Random.value;
			//float fissureDistance = 8f;
			for (int i = 0; i < self.totalLunarDrops; i++)
			{
				float f = System.MathF.PI * 2f / self.totalLunarDrops * (i + offset);
				float x = Mathf.Cos(f) * self.lunarRadius;
				float z = Mathf.Sin(f) * self.lunarRadius;
				Vector3 position;
				MeridianEventTriggerInteraction meridianEvent = MeridianEventTriggerInteraction.instance;
				if(meridianEvent.meridianEventState == MeridianEventState.Phase2) {
					position = new Vector3(x, 0f, z) + self.gameObject.transform.position;
				} else {
					position = new Vector3(x, 0f, z) + meridianEvent.arenaCenter.transform.position;
				}

				if (Physics.Raycast(new Ray(position + Vector3.up * 50f, Vector3.down), out var hitInfo, 200f, LayerIndex.world.mask, QueryTriggerInteraction.Ignore)) {
					if(hitInfo.transform.name != "meshPMCake_Pillars") {
						self.fissureLocs.Add(hitInfo.point);
					} else {
						position = new Vector3(x * 1.2f, 0f, z * 1.2f) + self.gameObject.transform.position;
						if (Physics.Raycast(new Ray(position + Vector3.up * 1f, Vector3.down), out var hit, 200f, LayerIndex.world.mask, QueryTriggerInteraction.Ignore))
						{
							self.fissureLocs.Add(hitInfo.point);
						}
					}
				}
			}
			return true;
		};

		//On.RoR2.MeridianEventTriggerInteraction.SpawnOuterGeodes += (orig, self, state, spawnDelay) =>
		//{
		//	spawnDelay = 0;
		//	orig(self, state, spawnDelay);
		//};

		On.EntityStates.PrimeMeridian.LunarGazeLaserCharge.OnEnter += (orig, self) =>
		{
			orig(self);
			self.fireState = new Phase2CollossusLaser();
		};

		On.EntityStates.PrimeMeridian.LunarGazeLaserChargePlus.OnEnter += (orig, self) =>
		{
			orig(self);
			self.fireState = new Phase3CollossusLaser();
		};

		On.EntityStates.FalseSonBoss.FalseSonBossGenericStateWithSwing.GenerateClubOverlapAttack += (orig, attacker, inDamageStat, hitBoxGroup, isCrit, team, pushAwayForceOverride) =>
		{
			OverlapAttack attack = orig(attacker, inDamageStat, hitBoxGroup, isCrit, team, pushAwayForceOverride);
			attack.impactSound = RoR2.Audio.NetworkSoundEventIndex.Invalid;
			return attack;
		};

		//fix slam swing sound playing at the wrong time
		On.EntityStates.FalseSonBoss.FissureSlam.OnEnter += (orig, self) =>
		{
			FissureSlam.enterSoundString = "";
			orig(self);
		};
		On.EntityStates.FalseSonBoss.FissureSlamWindup.OnEnter += (orig, self) =>
		{
			FissureSlamWindup.enterSFXString = "";
			orig(self);
		};
		On.EntityStates.FalseSonBoss.FissureSlam.FixedUpdate += (orig, self) =>
		{
			Vector3 MoveDirection = self.characterDirection.moveVector;
			orig(self);
			self.characterDirection.moveVector = MoveDirection;

			if (self.fixedAge < 0.2f && self.characterDirection)
			{
				self.characterDirection.moveVector = self.characterBody.master.GetComponent<BaseAI>().currentEnemy.gameObject.transform.position - self.gameObject.transform.position;
			}
			//if (self.fixedAge < 0.4f && self.characterDirection)
			//{
			//	self.characterDirection.moveVector = self.GetAimRay().direction;
			//}
			if (self.fixedAge > 0.4f && self.fissureExplosionTimer == 0)
			{
				self.fissureExplosionTimer = 0.1f;
				self.fissureExplosionDelay += 0.1f;
				Util.PlaySound("Play_boss_falseson_skill1_swing", self.gameObject);
			}
			if (self.fixedAge > 0.7f && self.fissureExplosionTimer <= 0.1f)
			{
				self.fissureExplosionTimer = 0.2f;
				self.fissureExplosionDelay += 0.1f;
				EffectManager.SimpleSoundEffect(EntityStates.FalseSonBoss.FalseSonBossGenericStateWithSwing.impactSound.index, self.characterBody.footPosition, transmit: true);
			}
		};

		On.EntityStates.FalseSonBoss.SwatAwayPlayersWindup.OnEnter += (orig, self) =>
		{
			SwatAwayPlayersWindup.enterSFXString = "";
			orig(self);
		};
		On.EntityStates.FalseSonBoss.SwatAwayPlayersSlam.OnEnter += (orig, self) =>
		{
			SwatAwayPlayersSlam.enterSoundString = "";
			orig(self);
		};
		On.EntityStates.FalseSonBoss.SwatAwayPlayersSlam.FixedUpdate += (orig, self) =>
		{
			orig(self);
			if (self.fixedAge > 0.4f && !self.detonateNextFrame)
			{
				self.detonateNextFrame = true;
				Util.PlaySound("Play_boss_falseson_skill1_swing", self.gameObject);
			}
		};

		On.EntityStates.MeridianEvent.Phase1.FixedUpdate += (orig, self) =>
		{
			orig(self);
			if (self.fixedAge > 10f && !self.lightningStarted)
			{
				self.lightningStarted = true;
				if (NetworkServer.active)
				{
					self.meridianEventTriggerInteraction.SpawnOuterGeodes(state: true);
				}
			}
		};

		On.EntityStates.MeridianEvent.Phase3.SetAurelionitePresent += (orig, self) =>
		{
			GameObject falsesonboss = MeridianEventTriggerInteraction.bossTransform.gameObject;
			//Log.message(MeridianEventTriggerInteraction.instance.master);
			if (falsesonboss == null) return;
			CharacterBody characterBody = falsesonboss.GetComponent<CharacterBody>();
			if (characterBody == null) return;
			characterBody.inventory.SetEquipmentIndex(EquipmentCatalog.FindEquipmentIndex("EliteAurelioniteEquipment"));
			orig(self);

			//Inventory inventory = falsesonboss.GetComponent<Inventory>();
			//Log.message(inventory);
			//if (inventory == null) return;
			//inventory.SetEquipmentIndex(EquipmentCatalog.FindEquipmentIndex("EliteAurelioniteEquipment"));
			//	orig(self);
			//	Log.message("gild");
			//	Material gildoverlay = Addressables.LoadAssetAsync<Material>("RoR2/DLC2/Elites/EliteAurelionite/matEliteAurelioniteAffixOverlay.mat").WaitForCompletion();
			//	MeshRenderer mesh = MeridianEventTriggerInteraction.instance.colossusHead.transform.Find("meshPMStatueHeadBase").GetComponent<MeshRenderer>();
			//	//mesh.materials[0] = gildoverlay;
			//	//mesh.sharedMaterials[0] = gildoverlay;
			//	//mesh.sharedMaterials[1] = gildoverlay;
			//	//mesh.sharedMaterials[1] = gildoverlay;
			//	//Log.message(mesh.materials[0]);
			//	//Log.message(mesh.materials[1]);
			//	//Log.message(mesh.sharedMaterials[0]);
			//	//Log.message(mesh.sharedMaterials[1]);

			//	Material[] materials = mesh.materials;
			//	ArrayUtils.ArrayAppend(ref materials, materials[0]);
			//	materials[0] = gildoverlay;
			//	mesh.materials = materials;
			//	Material[] sharedmaterials = mesh.sharedMaterials;
			//	ArrayUtils.ArrayAppend(ref sharedmaterials, gildoverlay);
			//	sharedmaterials[0] = gildoverlay;
			//	mesh.sharedMaterials = sharedmaterials;
			//	//mesh.sharedMaterial	= gildoverlay;
		};

		On.RoR2.HealthComponent.TakeDamageProcess += test;
	}

	private void test(On.RoR2.HealthComponent.orig_TakeDamageProcess orig, HealthComponent self, DamageInfo damageInfo)
	{
		//orig(self)
		Log.message("idk");
	}

	private void Update()
	{
		if (Input.GetKeyDown(KeyCode.F2))
		{
			//Material gildoverlay = Addressables.LoadAssetAsync<Material>("RoR2/DLC2/Elites/EliteAurelionite/matEliteAurelioniteAffixOverlay.mat").WaitForCompletion();
			//Log.message("sound");
			//Util.PlaySound(FissureSlamWindup.enterSFXString, transform.gameObject);
			//GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
			//MeshRenderer mesh = cube.GetComponent<MeshRenderer>();
			//Material[] materials = mesh.sharedMaterials;
			//ArrayUtils.ArrayAppend(ref materials, gildoverlay);
			//mesh.sharedMaterials = materials;
			//Material[] sharedmaterials = mesh.sharedMaterials;
			//ArrayUtils.ArrayAppend(ref sharedmaterials, gildoverlay);
			//mesh.sharedMaterials = sharedmaterials;

			//foreach (PlayerCharacterMasterController player in PlayerCharacterMasterController.instances)
			//{
			//	cube.transform.position = player.transform.position;
			//}
		}
	}

	Component CopyComponent(Component original, GameObject destination)
	{
		System.Type type = original.GetType();
		Component copy = destination.AddComponent(type);
		System.Reflection.FieldInfo[] fields = type.GetFields();
		foreach (System.Reflection.FieldInfo field in fields)
		{
			field.SetValue(copy, field.GetValue(original));
		}
		return copy;
	}
}

public class GildIfAurie : MonoBehaviour{
	
	void Start() {
		//Inventory inventory = gameObject.GetComponent<Inventory>();
		//if(inventory) {
		//	inventory.SetEquipmentIndex(EquipmentCatalog.FindEquipmentIndex("EliteAurelioniteEquipment"));
		//}
	}
}
