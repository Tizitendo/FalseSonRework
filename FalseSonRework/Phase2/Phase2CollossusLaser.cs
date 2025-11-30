using BepInEx;
using EntityStates;
using EntityStates.FalseSonBoss;
using EntityStates.PrimeMeridian;
using Logger;
using RoR2;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;
using UnityEngine.UIElements;
using static RoR2.Skills.SkillFamily;

namespace FalseSonRework;

public class Phase2CollossusLaser : BaseState
{
	private class LaserTargetInfo
	{
		public GameObject laserEffect;
		public Transform laserEffectEnd;
		public HurtBox hurtbox;
		public CharacterBody body;
		public float lockOnStopwatch;
		public bool isLockOnDelayComplete;
		public Vector3 lastLockedOnPosition;
		public Vector3 lastPosition;
	}

	public static GameObject effectPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/LunarGazeFireEffect.prefab").WaitForCompletion();
	public static GameObject hitEffectPrefab;
	public static GameObject laserPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/LunarGazeFireLaser.prefab").WaitForCompletion();
	public static GameObject laserPlusPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/LunarGazePlusFireLaser.prefab").WaitForCompletion();
	public static GameObject burstEffectPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/meridian/LunarGazeBlastVFX.prefab").WaitForCompletion();
	public static GameObject laserShadow = Addressables.LoadAssetAsync<GameObject>("RoR2/Base/Vagrant/ChargeVagrantNova.prefab").WaitForCompletion();
	public static GameObject laserShadowIndicator = Addressables.LoadAssetAsync<GameObject>("RoR2/Base/Vagrant/VagrantNovaAreaIndicator.prefab").WaitForCompletion();
	public static Color defaultEyeColor = new Color(1f, 1f, 1f, 1f);
	public static Color defaultEyeEmissionColor = new Color(0.980f, 0.318f, 0.325f, 1.000f);
	public const string playAttackSoundString = "Play_boss_falseson_skill3_lunarGaze_start";
	public const string playLoopSoundString = "Play_boss_falseson_skill3_lunarGaze_active_loop";
	public const string stopLoopSoundString = "Stop_boss_falseson_skill3_lunarGaze_active_loop";
	public const float damageCoefficient = 3; //5
	public const float force = 100;
	public const float minSpread = 0;
	public const float maxSpread = 0;
	public const int bulletCount = 1;
	public const float fireFrequency = 2;
	public const float maxDistance = 2000;
	private float duration = 9;
	public const float lockOnAngle = 3;
	public const float procCoefficientPerTick = 1;
	public const float lockOnDelayDuration = 1f;
	public const float windDownDuration = 2;
	public const float lunarRuinProcChancePerBullet = 0.01f;

	private HurtBox lockedOnHurtBox;
	private float fireStopwatch = 0;
	private float stopwatch = 0;
	private float lockOnDelayStopwatch = 0;
	private bool isLockOnDelayComplete;
	private float windDownStopwatch;
	private bool isWindingDown;
	private Ray aimRay;
	private Transform meridianStatueHeadTransform;
	private BullseyeSearch enemyFinder;
	private GameObject meridianStatueHeadObject;
	private Transform muzzleTransform;
	private Transform laserTargetStartTransform;
	private List<LaserTargetInfo> laserTargets;
	private Color currentEyeColor;
	private Color currentEyeEmissionColor;

	protected bool isPlus = false;

	public override void OnEnter()
	{
		base.OnEnter();
		Util.PlaySound(playAttackSoundString, MeridianEventTriggerInteraction.instance.arenaCenter.gameObject);
		if (base.isAuthority)
		{
			base.characterBody.RecalculateStats();
		}
		AimAnimator aimAnimator = GetAimAnimator();
		if ((bool)aimAnimator)
		{
			aimAnimator.enabled = true;
		}
		meridianStatueHeadObject = base.gameObject;
		meridianStatueHeadTransform = meridianStatueHeadObject.transform;
		MeshRenderer component = MeridianEventTriggerInteraction.instance.colossusHeadEyeMeshRenderer.GetComponent<MeshRenderer>();
		currentEyeColor = component.material.GetColor("_Color");
		currentEyeEmissionColor = component.material.GetColor("_EmColor");
		if ((bool)meridianStatueHeadTransform)
		{
			ChildLocator component2 = meridianStatueHeadTransform.GetComponent<ChildLocator>();
			if ((bool)component2)
			{
				muzzleTransform = component2.FindChild("HeadMuzzleLaser");
			}
		}
		if ((bool)burstEffectPrefab)
		{
			Object.Instantiate(burstEffectPrefab, muzzleTransform.position, muzzleTransform.rotation).transform.parent = muzzleTransform;
		}
		laserTargetStartTransform = MeridianEventTriggerInteraction.instance.arenaCenter;
		aimRay = new Ray(meridianStatueHeadTransform.position, meridianStatueHeadTransform.forward);
		enemyFinder = new BullseyeSearch();
		if ((bool)base.characterBody)
		{
			enemyFinder.viewer = base.characterBody;
		}
		enemyFinder.maxDistanceFilter = maxDistance;
		enemyFinder.maxAngleFilter = lockOnAngle;
		enemyFinder.searchOrigin = aimRay.origin;
		enemyFinder.searchDirection = aimRay.direction;
		enemyFinder.filterByLoS = false;
		enemyFinder.sortMode = BullseyeSearch.SortMode.Angle;
		enemyFinder.teamMaskFilter = TeamMask.allButNeutral;
		if ((bool)base.teamComponent)
		{
			enemyFinder.teamMaskFilter.RemoveTeam(base.teamComponent.teamIndex);
		}
		enemyFinder.searchOrigin = aimRay.origin;
		enemyFinder.searchDirection = aimRay.direction;
		enemyFinder.maxAngleFilter = 270f;
		enemyFinder.maxDistanceFilter = 9999f;
		enemyFinder.filterByLoS = false;
		enemyFinder.RefreshCandidates();
		IEnumerable<HurtBox> results = enemyFinder.GetResults();
		laserTargets = new List<LaserTargetInfo>();
		foreach (HurtBox item in results)
		{
			if(isPlus) {
				duration = 7;
			} else {
				duration = 12;
			}
			if ((bool)item.healthComponent)
			{
				CharacterBody component3 = item.healthComponent.gameObject.GetComponent<CharacterBody>();
				if ((bool)component3 && component3.isPlayerControlled && (bool)muzzleTransform && (bool)laserPrefab)
				{
					LaserTargetInfo laserTargetInfo = new LaserTargetInfo();
					if(isPlus) {
						laserTargetInfo.laserEffect = Object.Instantiate(laserPlusPrefab, muzzleTransform.position, muzzleTransform.rotation);
					} else {
						laserTargetInfo.laserEffect = Object.Instantiate(laserPrefab, muzzleTransform.position, muzzleTransform.rotation);
					}
					laserTargetInfo.laserEffect.transform.parent = muzzleTransform;
					ChildLocator component4 = laserTargetInfo.laserEffect.GetComponent<ChildLocator>();
					laserTargetInfo.laserEffectEnd = component4.FindChild("LaserEnd");
					laserTargetInfo.hurtbox = item;
					laserTargetInfo.body = component3;
					laserTargetInfo.lastLockedOnPosition = laserTargetStartTransform.transform.position;
					laserTargetInfo.lastPosition = laserTargetStartTransform.transform.position;
					Util.PlaySound(playLoopSoundString, laserTargetInfo.laserEffectEnd.gameObject);
					laserTargets.Add(laserTargetInfo);
					
					//if(isPlus) {
					//	LineRenderer laserline = laserTargetInfo.laserEffect.GetComponent<LineRenderer>();
					//	laserline.endColor = Color.white;
					//	laserline.startColor = Color.white;
					//	GameObject Laser = laserTargetInfo.laserEffect.transform.Find("LaserTitan 3 (1)").gameObject;
					//	laserline = Laser.GetComponent<LineRenderer>();
					//	laserline.endColor = Color.red;
					//	laserline.startColor = Color.red;
					//	Laser = Laser.transform.Find("LaserTitan 3 (2)").gameObject;
					//	laserline = Laser.GetComponent<LineRenderer>();
					//	laserline.endColor = Color.red;
					//	laserline.startColor = Color.red;
					//}
				}
			}
		}

		if (!muzzleTransform.gameObject.GetComponent<Light>()) {
			Light light = muzzleTransform.gameObject.AddComponent<Light>();
			light.range = 10000f;
			light.shadows = (LightShadows)QualitySettings.shadows;
			light.shadowCustomResolution = (int)QualitySettings.shadowResolution * 2000;
			light.shadowBias = 0;
			light.shape = LightShape.Box;
			light.shadowBias = -10;
			light.shadowNearPlane = 350;
			light.intensity = 5;
			if(isPlus) {
				light.color = new Color(0.2472f, 0.5697f, 1f);
			} else {
				light.color = defaultEyeEmissionColor;
			}
		} else {
			Light light = muzzleTransform.gameObject.GetComponent<Light>();
			light.enabled = true;
			if (isPlus)
			{
				light.color = new Color(0.2472f, 0.5697f, 1f);
			}
			else
			{
				light.color = defaultEyeEmissionColor;
			}
		}
	}

	public override void OnExit()
	{
		muzzleTransform.gameObject.GetComponent<Light>().enabled = false;
		foreach (LaserTargetInfo laserTarget in laserTargets)
		{
			Util.PlaySound(stopLoopSoundString, laserTarget.laserEffectEnd.gameObject);
			EntityState.Destroy(laserTarget.laserEffect);
		}
		MeshRenderer component = MeridianEventTriggerInteraction.instance.colossusHeadEyeMeshRenderer.GetComponent<MeshRenderer>();
		component.material.SetColor("_Color", defaultEyeColor);
		component.material.SetColor("_EmColor", defaultEyeEmissionColor);
		base.OnExit();
	}

	private void OnDrawGizmos()
	{
		aimRay = GetAimRay();
		Gizmos.color = Color.green;
		Gizmos.DrawLine(aimRay.origin, aimRay.origin + aimRay.direction.normalized * 10f);
		Gizmos.DrawSphere(aimRay.origin, 2f);
	}

	public override void FixedUpdate()
	{
		base.FixedUpdate();
		fireStopwatch += GetDeltaTime();
		stopwatch += GetDeltaTime();
		if (!isWindingDown)
		{
			UpdateTargettingLasers();
		}
		else
		{
			windDownStopwatch += GetDeltaTime();
			RetractLasers();
			ResetEyeColor();
		}
		if (fireStopwatch > 1f / fireFrequency)
		{
			fireStopwatch -= 1f / fireFrequency;
		}
		if (stopwatch > duration - windDownDuration && !isWindingDown)
		{
			isWindingDown = true;
		}
		if (base.isAuthority && stopwatch > duration)
		{
			LunarGazeLaserEnd nextState = new LunarGazeLaserEnd();
			outer.SetNextState(nextState);
		}
	}

	public override InterruptPriority GetMinimumInterruptPriority()
	{
		return InterruptPriority.Death;
	}

	private void UpdateTargettingLasers()
	{
		float deltaTime = GetDeltaTime();
		foreach (LaserTargetInfo laserTarget in laserTargets)
		{
			if (laserTarget == null || laserTarget.body == null || !laserTarget.body.healthComponent || !laserTarget.body.healthComponent.alive)
			{
				continue;
			}
			Vector3 target;
			target = laserTarget.hurtbox.transform.position;
			if (Physics.Raycast(new Ray(muzzleTransform.position, laserTarget.hurtbox.transform.position - muzzleTransform.position), out var hitInfo, 2000f, LayerIndex.world.mask, QueryTriggerInteraction.Ignore) &&
			hitInfo.distance < Vector3.Distance(laserTarget.hurtbox.transform.position, muzzleTransform.position))
			{
				laserTarget.lockOnStopwatch = System.Math.Max(laserTarget.lockOnStopwatch - deltaTime, 0);
				if (isPlus)
				{
					laserTarget.lockOnStopwatch = System.Math.Max(laserTarget.lockOnStopwatch, 0.5f);
				}
			} else {
				laserTarget.lockOnStopwatch = System.Math.Min(laserTarget.lockOnStopwatch + deltaTime, 3);
			}

			if(Vector3.Distance(Vector3.zero, Vector3.Normalize(target - laserTarget.lastPosition) * laserTarget.lockOnStopwatch / lockOnDelayDuration) < Vector3.Distance(Vector3.zero, target - laserTarget.lastPosition)) {
				target = laserTarget.lastPosition + Vector3.Normalize(target - laserTarget.lastPosition) * laserTarget.lockOnStopwatch / lockOnDelayDuration;
			}
			laserTarget.lastPosition = target;

			Vector3 direction = target - muzzleTransform.position;
			Ray ray = new Ray(muzzleTransform.position, direction);
			if ((bool)laserTarget.laserEffect)
			{
				target = ((!Util.CharacterRaycast(meridianStatueHeadObject, ray, out hitInfo, maxDistance, (int)LayerIndex.world.mask | (int)LayerIndex.entityPrecise.mask, QueryTriggerInteraction.UseGlobal)) ? ray.GetPoint(maxDistance) : hitInfo.point);
				laserTarget.laserEffect.transform.rotation = Util.QuaternionSafeLookRotation(target - muzzleTransform.position);
				laserTarget.laserEffectEnd.transform.position = target;
			}
			if (fireStopwatch > 1f / fireFrequency)
			{
				string targetMuzzle = "HeadMuzzleLaser";
				FireBullet(meridianStatueHeadTransform, ray, targetMuzzle, (target - ray.origin).magnitude + 0.1f);
			}
		}
	}

	private void RetractLasers()
	{
		_ = laserTargets;
		foreach (LaserTargetInfo laserTarget in laserTargets)
		{
			float num = windDownStopwatch / windDownDuration;
			float a = num * num * num;
			laserTarget.laserEffectEnd.transform.position = Vector3.Lerp(laserTarget.laserEffectEnd.transform.position, muzzleTransform.position, Mathf.Min(a, 1f));
			Vector3 direction = laserTarget.laserEffectEnd.transform.position - muzzleTransform.position;
			Vector3 vector = laserTarget.laserEffectEnd.transform.position;
			Ray ray = new Ray(muzzleTransform.position, direction);
			if ((bool)laserTarget.laserEffect)
			{
				if (Util.CharacterRaycast(meridianStatueHeadObject, ray, out var hitInfo, (vector - muzzleTransform.position).magnitude, (int)LayerIndex.world.mask | (int)LayerIndex.entityPrecise.mask, QueryTriggerInteraction.UseGlobal))
				{
					vector = hitInfo.point;
				}
				laserTarget.laserEffect.transform.rotation = Util.QuaternionSafeLookRotation(vector - muzzleTransform.position);
				laserTarget.laserEffectEnd.transform.position = vector;
			}
			if (fireStopwatch > 1f / fireFrequency)
			{
				string targetMuzzle = "HeadMuzzleLaser";
				FireBullet(meridianStatueHeadTransform, ray, targetMuzzle, (vector - ray.origin).magnitude + 0.1f);
			}
		}
	}

	private void ResetEyeColor()
	{
		MeshRenderer component = MeridianEventTriggerInteraction.instance.colossusHeadEyeMeshRenderer.GetComponent<MeshRenderer>();
		float num = windDownStopwatch / windDownDuration;
		float num2 = 1f - num;
		float a = 1f - num2 * num2;
		Color EyeColor = Color.Lerp(currentEyeColor, defaultEyeColor, Mathf.Min(a, 1f));
		Color EmisionEyeColor = Color.Lerp(currentEyeEmissionColor, defaultEyeEmissionColor, Mathf.Min(a, 1f));
		component.material.SetColor("_Color", EyeColor);
		component.material.SetColor("_EmColor", EmisionEyeColor);
	}

	private void FireBullet(Transform modelTransform, Ray aimRay, string targetMuzzle, float maxDistance)
	{
		DamageTypeCombo damageType = new DamageTypeCombo
		{
			damageType = DamageType.Generic,
			damageTypeExtended = DamageTypeExtended.Generic,
			damageSource = DamageSource.NoneSpecified
		};
		if ((bool)effectPrefab)
		{
			EffectManager.SimpleMuzzleFlash(effectPrefab, base.gameObject, targetMuzzle, transmit: false);
		}
		if (base.isAuthority)
		{
			if (Util.CheckRoll(lunarRuinProcChancePerBullet))
			{
				damageType.damageType = DamageType.LunarRuin;
				damageType.damageTypeExtended = DamageTypeExtended.ApplyBuffPermanently;
			}
			BulletAttack bulletAttack = new BulletAttack();
			bulletAttack.owner = base.gameObject;
			bulletAttack.weapon = base.gameObject;
			bulletAttack.origin = aimRay.origin;
			bulletAttack.aimVector = aimRay.direction;
			bulletAttack.minSpread = minSpread;
			bulletAttack.maxSpread = maxSpread;
			bulletAttack.bulletCount = 1u;
			bulletAttack.damage = damageCoefficient * damageStat / fireFrequency;
			bulletAttack.force = force;
			bulletAttack.damageType = damageType;
			bulletAttack.muzzleName = targetMuzzle;
			bulletAttack.hitEffectPrefab = hitEffectPrefab;
			bulletAttack.procCoefficient = procCoefficientPerTick;
			bulletAttack.HitEffectNormal = false;
			bulletAttack.radius = 0f;
			bulletAttack.maxDistance = maxDistance;
			bulletAttack.Fire();
		}
	}
}

public class Phase3CollossusLaser : Phase2CollossusLaser
{
	public override void OnEnter()
	{
		isPlus = true;
		base.OnEnter();
	}
}
