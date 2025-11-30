using BepInEx;
using EntityStates;
using EntityStates.FalseSonBoss;
using Logger;
using RoR2;
using RoR2.Projectile;
using System.Net.NetworkInformation;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace FalseSonRework;

public class Phase1Devastator : BaseState
{
    private float duration = 4f;
    private float damageCoefficient = 2f;
    public static float slamEffectDelay = 2;
    public static float playerLightningDelay = 2.8f;
    public static GameObject projectilePrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/PrimeDevastatorProjectile.prefab").WaitForCompletion();
    public static GameObject blastImpactEffectPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/PrimeDevastatorBlastImpactVFX.prefab").WaitForCompletion();
    public static GameObject blastEffectPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/PrimeDevastatorBlastVFX.prefab").WaitForCompletion();
    public static GameObject disablingLightningPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/meridian/DisableSkillsLightning/LightningStrikeInstance_DisableSkills.prefab").WaitForCompletion();
    public static GameObject lightningEffectPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/meridian/DisableSkillsLightning/FalseSonLightningStrikeImpactEffect.prefab").WaitForCompletion();
    public static GameObject fissureSlamExplosionPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/FissureSlamInAirExplosion.prefab").WaitForCompletion();
    public static float blastRadius = 10;
    public static float blastProcCoefficient = 1;
    public static float blastDamageCoefficient = 3;
    public static float blastForce = 1000;
    public static Vector3 blastBonusForce = new Vector3(0, 0, 0);
    public static float arcAngle = 7f;
    public static float spreadBloomValue = 0.3f;
    public static GameObject chargeEffectPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/PrimeDevastatorChargeVFX.prefab").WaitForCompletion();
    public static string chargeSoundString = "Play_boss_falseson_skill4_primeDevastator_lightning_buildup";
	public static float lastActivate = -90;

	private Transform modelTransform;
    protected Transform muzzleTransform;
    private Ray projectileRay;
    private bool chargeEffectSpawned;
    private bool slamEffectSpawned;
    private int originalLayer;
    private bool collisionOn = true;
	private bool orbsSpawned = false;
	private float orbSpawnTimer;
	private int orbNumber;

	protected bool isPlus = false;

    public override void OnEnter()
    {
        Log.message(isPlus);
        if (lastActivate + 50 >= Time.time && !isPlus)
        {
            outer.SetNextState(new Phase1Dash());
            return;
        }
        lastActivate = Time.time;

        EntityStateMachine entityStateMachine = EntityStateMachine.FindByCustomName(base.characterBody.gameObject, "Weapon");
        if (entityStateMachine != null)
        {
            entityStateMachine.SetNextStateToMain();
        }
        base.OnEnter();
        PlayAnimation("FullBody, Override", "PrimeDevastator", "PrimeDevastator.playbackRate", duration);
        Util.PlaySound(chargeSoundString, base.gameObject);
        modelTransform = GetModelTransform();
        originalLayer = base.gameObject.layer;
    }

    public override void FixedUpdate()
    {
        base.FixedUpdate();
        if (!chargeEffectSpawned && base.fixedAge > duration * 0.3f)
        {
            chargeEffectSpawned = true;
        }
        if (!slamEffectSpawned && base.fixedAge > slamEffectDelay)
        {
            slamEffectSpawned = true;
            DetonateAuthority();
            ChainEffectToPlayers();
        }
        Log.message(base.fixedAge - playerLightningDelay);
		Log.message(orbsSpawned);
		if (isPlus && !orbsSpawned && base.isAuthority && base.fixedAge > playerLightningDelay)
		{
			orbSpawnTimer += Time.deltaTime;
			if (orbSpawnTimer > 0.5f)
			{
                //FireDevastator("MuzzleOrb1");
				orbNumber++;
				orbSpawnTimer = 0f;
			}
			if (orbNumber >= 4)
			{
				orbsSpawned = true;
			}
		}
		if (base.fixedAge >= duration - 1 && base.isAuthority)
        {
            if (isPlus)
            {
                //outer.SetNextStateToMain();
				outer.SetNextState(new SpawnDevastators());
			} else {
				outer.SetNextState(new Phase1Dash());
			}
		}
    }

    private void ChainEffectToPlayers()
    {
        foreach (PlayerCharacterMasterController instance in PlayerCharacterMasterController.instances)
        {
            if (!(instance == null))
            {
                CharacterBody body = instance.master.GetBody();
                if (!(body == null) && (bool)body.healthComponent && body.healthComponent.alive)
                {
                    CreateOrbChain(modelTransform.position, body.mainHurtBox);
                }
            }
        }
    }

    private void CreateOrbChain(Vector3 sourceOrigin, HurtBox targetHurtbox)
    {
        Phase1SkillAttack primeDevastatorChainOrb;
        if(isPlus) {
            primeDevastatorChainOrb = new Phase3SkillAttack();
		} else {
			primeDevastatorChainOrb = new Phase1SkillAttack();
		}
        primeDevastatorChainOrb.origin = sourceOrigin;
        primeDevastatorChainOrb.target = targetHurtbox;
        primeDevastatorChainOrb.lightningEffectPrefab = lightningEffectPrefab;
        primeDevastatorChainOrb.blastRadius = blastRadius;
        RoR2.Orbs.OrbManager.instance.AddOrb(primeDevastatorChainOrb);
    }

	public override void OnExit()
    {
        ToggleCollision(collide: true);
        base.OnExit();
    }

    protected BlastAttack.Result DetonateAuthority()
    {
        return new BlastAttack
        {
            attacker = base.gameObject,
            baseDamage = damageStat * blastDamageCoefficient,
            baseForce = blastForce,
            bonusForce = blastBonusForce,
            crit = RollCrit(),
            falloffModel = BlastAttack.FalloffModel.None,
            procCoefficient = blastProcCoefficient,
            radius = blastRadius,
            position = base.gameObject.transform.position,
            attackerFiltering = AttackerFiltering.NeverHitSelf,
            impactEffect = EffectCatalog.FindEffectIndexFromPrefab(blastImpactEffectPrefab),
            teamIndex = base.teamComponent.teamIndex
        }.Fire();
    }

    public override void TriggerAnimationEvent(string eventName)
    {
        if (base.isAuthority && eventName == "ToggleCollision")
        {
            collisionOn = !collisionOn;
            ToggleCollision(collisionOn);
        }
    }

    private void ToggleCollision(bool collide)
    {
        if (collide)
        {
            base.gameObject.layer = originalLayer;
        }
        else
        {
            base.gameObject.layer = LayerIndex.GetAppropriateFakeLayerForTeam(base.teamComponent.teamIndex).intVal;
        }
        base.characterMotor?.Motor.RebuildCollidableLayers();
    }

    public override InterruptPriority GetMinimumInterruptPriority()
    {
        return InterruptPriority.Frozen;
    }
}

public class Phase3Devastator : Phase1Devastator
{
	public override void OnEnter()
	{
		isPlus = true;
		base.OnEnter();
	}
}

public class SpawnDevastators : BaseState
{
    private bool orbsSpawned;
    private float orbSpawnTimer = 0.5f;
    private Transform modelTransform;
    private int orbNumber = 0;
    GameObject projectilePrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/PrimeDevastatorProjectile.prefab").WaitForCompletion();
	private float damageCoefficient = 2f;
	public static float spreadBloomValue = 0.3f;

	public void Start() {
        modelTransform = GetModelTransform();
	}

	public override void FixedUpdate() {
		orbSpawnTimer += Time.deltaTime;
		if (orbSpawnTimer > 0.5f)
		{
			FireDevastator("MuzzleOrb1");
			orbNumber++;
			orbSpawnTimer = 0f;
		}
		if (orbNumber >= 4)
		{
			orbsSpawned = true;
		}
        if(orbNumber >= 4) {
            outer.SetNextStateToMain();
        }
	}

	private void FireDevastator(string targetMuzzle)
	{
		Ray projectileRay = GetAimRay();
		if ((bool)modelTransform)
		{
			ChildLocator component = modelTransform.GetComponent<ChildLocator>();
			if ((bool)component)
			{
				Transform transform = component.FindChild(targetMuzzle);
				if ((bool)transform)
				{
					projectileRay.origin = transform.position;
				}
			}
		}
		if (base.isAuthority)
		{
			FireProjectileInfo fireProjectileInfo = new FireProjectileInfo
			{
				projectilePrefab = projectilePrefab,
				position = base.gameObject.transform.position + new Vector3(7f, 0f, 0f),
				rotation = Quaternion.identity,
				owner = base.gameObject,
				damage = damageStat * damageCoefficient,
				force = 0f,
				crit = Util.CheckRoll(critStat, base.characterBody.master)
			};
			ProjectileManager.instance.FireProjectile(fireProjectileInfo);
		}
		base.characterBody.AddSpreadBloom(spreadBloomValue);
	}
}
