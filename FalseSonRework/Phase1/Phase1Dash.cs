using BepInEx;
using EntityStates;
using EntityStates.FalseSonBoss;
using RoR2;
using RoR2.Projectile;
using System.Net.NetworkInformation;
using UnityEngine;
using static UnityEngine.UI.Image;
using UnityEngine.AddressableAssets;
using EntityStates.AffixVoid;
using UnityEngine.Networking;
using RoR2.CharacterAI;
using System.Linq;
using System.Collections.Generic;
using Logger;

namespace FalseSonRework;

public class Phase1Dash : BaseState
{
	private Transform modelTransform;
	public static GameObject dashPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/CorruptedPathsDash.prefab").WaitForCompletion();
	public static GameObject hitEffectPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/Base/Brother/OmniImpactVFXBrotherLunarShardExplosion.prefab").WaitForCompletion();
	public static float smallHopVelocity = 0.35f;
	public static float dashPrepDuration = 0.8f;
	public static float dashDuration = 0.05f;
	public static float speedCoefficient = 1000f;
	public static float gapToEnemy = 15f;
	public static string beginSoundString = "Play_boss_falseson_skill3_dash";
	public static string endSoundString;
	public static float damageCoefficient = 2f;
	public static float procCoefficient = 1;
	public static float hitPauseDuration = 0;

	private float stopwatch;
	private Vector3 dashVector = Vector3.zero;
	private Animator animator;
	private CharacterModel characterModel;
	private HurtBoxGroup hurtboxGroup;
	private OverlapAttack overlapAttack;
	private ChildLocator childLocator;
	private bool isDashing;
	private bool inHitPause;
	private float hitPauseTimer;
	private CameraTargetParams.AimRequest aimRequest;
	private CharacterBody survivorBody;
	public static GameObject explosionEffect;
	public BlastAttack explosionAttack;
	private float maxHealth;
	private int originalLayer;
	public bool hasHit { get; private set; }
	public int dashIndex { private get; set; }
	public GameObject target;

	public override void OnEnter()
	{
		base.OnEnter();
		List<GameObject> players = new List<GameObject>();
		foreach (PlayerCharacterMasterController instance in PlayerCharacterMasterController.instances)
		{
			if (!(instance == null))
			{
				CharacterBody body = instance.master.GetBody();
				if (!(body == null) && (bool)body.healthComponent && body.healthComponent.alive)
				{
					players.Add(instance.master.GetBodyObject());
				}
			}
		}
		if(players.Count == 0) {
			outer.SetNextStateToMain();
			return;
		}
		Util.ShuffleList(players);
		target = players[0];
		dashDuration = (Vector3.Distance(target.transform.position, base.transform.position) - gapToEnemy) / speedCoefficient;
		BaseAI.Target currentEnemy = base.characterBody.master.GetComponent<BaseAI>().currentEnemy;

		Util.PlaySound(beginSoundString, base.gameObject);
		modelTransform = GetModelTransform();
		survivorBody = base.gameObject.GetComponent<CharacterBody>();
		if ((bool)base.cameraTargetParams)
		{
			aimRequest = base.cameraTargetParams.RequestAimType(CameraTargetParams.AimType.Aura);
		}
		if ((bool)modelTransform)
		{
			animator = modelTransform.GetComponent<Animator>();
			characterModel = modelTransform.GetComponent<CharacterModel>();
			childLocator = modelTransform.GetComponent<ChildLocator>();
			hurtboxGroup = modelTransform.GetComponent<HurtBoxGroup>();
			_ = (bool)childLocator;
		}
		SmallHop(base.characterMotor, smallHopVelocity);
		PlayAnimation("FullBody, Override", "StepBrothersPrep", "StepBrothersPrep.playbackRate", dashPrepDuration);
		//dashVector = base.inputBank.aimDirection;
		dashVector = Vector3.Normalize(target.transform.position - base.transform.position);
		overlapAttack = InitMeleeOverlap(0f, hitEffectPrefab, modelTransform, "StepBrothers");
		if (NetworkServer.active)
		{
			base.characterBody.AddBuff(RoR2Content.Buffs.HiddenInvincibility.buffIndex);
		}
	}

	private void CreateDashEffect()
	{
		Transform transform = childLocator.FindChild("DashCenter");
		if ((bool)transform && (bool)dashPrefab)
		{
			Object.Instantiate(dashPrefab, transform.position, Util.QuaternionSafeLookRotation(dashVector), transform);
		}
	}

	public override void FixedUpdate()
	{
		base.FixedUpdate();
		stopwatch += GetDeltaTime();
		base.characterDirection.moveVector = base.inputBank.aimDirection;
		if (stopwatch > dashPrepDuration && !isDashing)
		{
			isDashing = true;
			//dashVector = base.inputBank.aimDirection;
			dashVector = Vector3.Normalize(target.transform.position - base.transform.position);
			CreateDashEffect();
			PlayCrossfade("FullBody, Override", "StepBrothersLoop", 0.1f);
			originalLayer = base.gameObject.layer;
			base.gameObject.layer = LayerIndex.GetAppropriateFakeLayerForTeam(base.teamComponent.teamIndex).intVal;
			base.characterMotor.Motor.RebuildCollidableLayers();
		}
		if (base.isAuthority && isDashing)
		{
			base.characterMotor.velocity = Vector3.zero;
			base.characterMotor.rootMotion += dashVector * speedCoefficient * GetDeltaTime();
		}
		if (stopwatch >= dashDuration + dashPrepDuration && base.isAuthority)
		{
			outer.SetNextState(GetNextStateAuthority());
		}
	}

	public override void OnExit()
	{
		base.gameObject.layer = originalLayer;
		base.characterMotor.Motor.RebuildCollidableLayers();
		Util.PlaySound(endSoundString, base.gameObject);
		if (base.isAuthority)
		{
			base.characterMotor.velocity *= -0.3f;
			SmallHop(base.characterMotor, smallHopVelocity);
		}
		aimRequest?.Dispose();
		_ = (bool)childLocator;
		PlayAnimation("FullBody, Override", "StepBrothersLoopExit");
		if (NetworkServer.active)
		{
			base.characterBody.RemoveBuff(RoR2Content.Buffs.HiddenInvincibility.buffIndex);
		}
		base.OnExit();
	}

	public override void OnSerialize(NetworkWriter writer)
	{
		base.OnSerialize(writer);
		writer.Write((byte)dashIndex);
	}

	public override void OnDeserialize(NetworkReader reader)
	{
		base.OnDeserialize(reader);
		dashIndex = reader.ReadByte();
	}

	protected virtual EntityState GetNextStateAuthority()
	{
		base.skillLocator.primary.DeductStock(2);
		return new FissureSlam();
	}

	public override InterruptPriority GetMinimumInterruptPriority()
	{
		return InterruptPriority.Frozen;
	}
}
