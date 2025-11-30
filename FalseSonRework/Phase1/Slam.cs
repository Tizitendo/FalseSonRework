using BepInEx;
using EntityStates;
using EntityStates.FalseSonBoss;
using RoR2;
using RoR2.CharacterAI;
using RoR2.Navigation;
using RoR2.Projectile;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;

namespace FalseSonRework;

public class Slam : BaseState
{
	//public const float baseDuration = 0.33f;
	//public const int totalFissures = 5;
	//public const float delayBetweenFissures = 0.001f;
	//public float charge;
	//public const float meleeAttackDelayPercent = 0.33f;
	//public const float swingDamageCoefficient = 3;
	//public const float blastRadius = 3;
	//public const float blastProcCoefficient = 1;
	//public const float blastDamageCoefficient = 4;
	//public const float blastForce = 900;
	//public const string enterSoundString = "Play_boss_falseson_skill1_swing";
	//public const string hitBoxGroupName = "Club";
	////public static Vector3 blastBonusForce;
	//public static GameObject blastImpactEffectPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/Base/Loader/OmniImpactVFXLoaderLightning.prefab").WaitForCompletion();
	//public static GameObject blastEffectPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/FissureSlamExplosion.prefab").WaitForCompletion();
	//public static GameObject fistEffectPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/FissureSlamFistEffect.prefab").WaitForCompletion();
	//public static GameObject swingEffectPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/FissureSlamSwingEffect.prefab").WaitForCompletion();
	//public static GameObject fissureSlamObject = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/FissureSlamCracks.prefa").WaitForCompletion();
	//public static GameObject crackWarningEffectPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/FissureSlamPredictionEffect.prefab").WaitForCompletion();
	////public static GameObject fissureExplosionEffectPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/FissureSlamExplosion.prefab").WaitForCompletion();
	//public static GameObject pillarProjectilePrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/FalseSonFissurePillar.prefab").WaitForCompletion();

	//private GameObject leftFistEffectInstance;
	//private GameObject rightFistEffectInstance;
	//private float duration;
	//private float meleeAttackDelay;
	//private bool slamComplete;
	//private bool spawnedColumns;
	//private float fissureExplosionDelay = 0.7f;
	//private float fissureExplosionTimer;
	//private NodeGraph nodeGraph;
	//private List<NodeGraph.NodeIndex> possibleNodesToTarget;
	//private List<GameObject> playersToTarget;
	//private List<Vector3> fissurePositions;
	//private Transform modelTransform;
	////private const float RaycastLength = 8f;
	//private bool stateAborted;
	//private static bool enableColumns = true;

	//public override void OnEnter()
	//{
	//	EntityStateMachine entityStateMachine = EntityStateMachine.FindByCustomName(base.characterBody.gameObject, "Weapon");
	//	if (entityStateMachine != null)
	//	{
	//		entityStateMachine.SetNextStateToMain();
	//	}
	//	base.OnEnter();
	//	if (!HasLoSToPlayer())
	//	{
	//		outer.SetNextStateToMain();
	//		return;
	//	}
	//	modelTransform = GetModelTransform();
	//	duration = baseDuration / attackSpeedStat;
	//	meleeAttackDelay = duration * meleeAttackDelayPercent;
	//	PlayAnimation("FullBody, Override", "ChargeSwingEnter", "ChargeSwing.playbackRate", duration);
	//	if ((bool)base.characterDirection)
	//	{
	//		base.characterDirection.moveVector = GetAimRay().direction;
	//	}
	//	if ((bool)modelTransform)
	//	{
	//		AimAnimator component = modelTransform.GetComponent<AimAnimator>();
	//		if ((bool)component)
	//		{
	//			component.enabled = true;
	//		}
	//	}
	//	Util.PlaySound(enterSoundString, base.gameObject);
	//	leftFistEffectInstance = Object.Instantiate(fistEffectPrefab, FindModelChild("HandR"));
	//	rightFistEffectInstance = Object.Instantiate(fistEffectPrefab, FindModelChild("HandL"));
	//	nodeGraph = SceneInfo.instance.GetNodeGraph(MapNodeGroup.GraphType.Ground);
	//	possibleNodesToTarget = nodeGraph.FindNodesInRange(base.characterBody.corePosition, 0f, 30f, HullMask.Human);
	//	playersToTarget = new List<GameObject>();
	//	fissurePositions = new List<Vector3>();
	//	if (NetworkServer.active)
	//	{
	//		foreach (PlayerCharacterMasterController instance in PlayerCharacterMasterController.instances)
	//		{
	//			if (!(instance == null) && !(instance.master.GetBodyObject() == null))
	//			{
	//				playersToTarget.Add(instance.master.GetBodyObject());
	//			}
	//		}
	//		Util.ShuffleList(playersToTarget);
	//		RaycastToFindGroundPointOfNextPlayer();
	//	}
	//	GlobalEventManager.onServerDamageDealt += OnDamageDealt;
	//}

	//private bool HasLoSToPlayer()
	//{
	//	if (base.characterBody.master.TryGetComponent<BaseAI>(out var component))
	//	{
	//		BaseAI.Target currentEnemy = component.currentEnemy;
	//		if (currentEnemy != null && component.currentEnemy.gameObject != null)
	//		{
	//			Vector3 corePosition = base.characterBody.corePosition;
	//			Vector3 position = currentEnemy.gameObject.transform.position;
	//			Vector3 normalized = (position - corePosition).normalized;
	//			float maxDistance = Vector3.Distance(corePosition, position);
	//			if (Physics.Raycast(corePosition, normalized, out var _, maxDistance, LayerIndex.world.mask.value))
	//			{
	//				return false;
	//			}
	//		}
	//	}
	//	return true;
	//}

	//private void OnDamageDealt(DamageReport damageReport)
	//{
	//	GameObject gameObject = base.gameObject;
	//	if (damageReport.attacker == gameObject && damageReport.damageInfo.inflictor == gameObject && (bool)damageReport.victim)
	//	{
	//		Vector3 vector = damageReport.victimBody.corePosition - gameObject.transform.position;
	//		vector.y = 0f;
	//		vector.Normalize();
	//		damageReport.victim.TakeDamageForce(vector * FalseSonBossGenericStateWithSwing.pushAwayForce);
	//	}
	//}

	//private void RaycastToFindGroundPointOfNextPlayer()
	//{
	//	if (fissurePositions == null || fissurePositions.Count >= totalFissures)
	//	{
	//		return;
	//	}
	//	if (fissurePositions.Count < playersToTarget.Count && playersToTarget.Count > 0)
	//	{
	//		if (Physics.Raycast(new Ray(playersToTarget[fissurePositions.Count].transform.position + Vector3.up * 1f, Vector3.down), out var hitInfo, 200f, LayerIndex.world.mask, QueryTriggerInteraction.Ignore))
	//		{
	//			fissurePositions.Add(hitInfo.point);
	//		}
	//		else
	//		{
	//			if (possibleNodesToTarget.Count < 1)
	//			{
	//				return;
	//			}
	//			int index = Random.Range(0, possibleNodesToTarget.Count);
	//			nodeGraph.GetNodePosition(possibleNodesToTarget[index], out var position);
	//			fissurePositions.Add(position);
	//			possibleNodesToTarget.RemoveAt(index);
	//		}
	//	}
	//	if (fissurePositions.Count >= playersToTarget.Count)
	//	{
	//		FillRemainingFissurePositions();
	//	}
	//}

	//private void FillRemainingFissurePositions()
	//{
	//	if (fissurePositions.Count >= totalFissures)
	//	{
	//		return;
	//	}
	//	int num = Mathf.Max(totalFissures - fissurePositions.Count, 0);
	//	for (int i = 0; i < num; i++)
	//	{
	//		if (possibleNodesToTarget.Count < 1)
	//		{
	//			break;
	//		}
	//		int index = Random.Range(0, possibleNodesToTarget.Count);
	//		nodeGraph.GetNodePosition(possibleNodesToTarget[index], out var position);
	//		fissurePositions.Add(position);
	//		possibleNodesToTarget.RemoveAt(index);
	//	}
	//}

	//public override void FixedUpdate()
	//{
	//	base.FixedUpdate();
	//	if (stateAborted)
	//	{
	//		return;
	//	}
	//	RaycastToFindGroundPointOfNextPlayer();
	//	if (!slamComplete && base.fixedAge >= meleeAttackDelay && (bool)base.characterDirection)
	//	{
	//		base.characterDirection.moveVector = GetAimRay().direction;
	//	}
	//	if (slamComplete && NetworkServer.active && !spawnedColumns)
	//	{
	//		fissureExplosionTimer += Time.deltaTime;
	//		if (fissureExplosionTimer > fissureExplosionDelay)
	//		{
	//			if (enableColumns)
	//			{
	//				int num = Mathf.Min(totalFissures, fissurePositions.Count);
	//				Vector3 position = base.characterBody.transform.position;
	//				position.z += 5f;
	//				for (int i = 0; i < num; i++)
	//				{
	//					Quaternion rotation = Quaternion.LookRotation(position - fissurePositions[i]);
	//					rotation *= Quaternion.Euler(Vector3.up * 180f);
	//					rotation.Set(0f, rotation.y, 0f, rotation.w);
	//					ProjectileManager.instance.FireProjectileWithoutDamageType(pillarProjectilePrefab, fissurePositions[i], rotation, base.gameObject, base.characterBody.damage * (blastDamageCoefficient * 0.2f), 0f, Util.CheckRoll(base.characterBody.crit, base.characterBody.master));
	//				}
	//			}
	//			spawnedColumns = true;
	//		}
	//	}
	//	if (slamComplete && spawnedColumns && base.fixedAge > duration)
	//	{
	//		outer.SetNextStateToMain();
	//	}
	//}

	//public override void TriggerAnimationEvent(string eventName)
	//{
	//	if (base.isAuthority && eventName == "DoSlamAttack")
	//	{
	//		slamComplete = true;
	//		FillRemainingFissurePositions();
	//		int num = Mathf.Min(totalFissures, fissurePositions.Count);
	//		for (int i = 0; i < num; i++)
	//		{
	//			EffectManager.SpawnEffect(crackWarningEffectPrefab, new EffectData
	//			{
	//				origin = fissurePositions[i] + Vector3.up * 0.01f
	//			}, transmit: true);
	//		}
	//		DetonateAuthority();
	//	}
	//}

	//public override void OnExit()
	//{
	//	GlobalEventManager.onServerDamageDealt -= OnDamageDealt;
	//	if (!stateAborted)
	//	{
	//		EntityState.Destroy(leftFistEffectInstance);
	//		EntityState.Destroy(rightFistEffectInstance);
	//		base.OnExit();
	//	}
	//}

	//protected BlastAttack.Result DetonateAuthority()
	//{
	//	if (base.isAuthority)
	//	{
	//		HitBoxGroup hitBoxGroup = FindHitBoxGroup(hitBoxGroupName);
	//		if ((bool)hitBoxGroup)
	//		{
	//			FalseSonBossGenericStateWithSwing.GenerateClubOverlapAttack(base.gameObject, damageStat * swingDamageCoefficient, hitBoxGroup, RollCrit(), GetTeam(), 1f).Fire();
	//		}
	//	}
	//	Vector3 position = FindModelChild("ClubExplosionPoint").transform.position;
	//	return new BlastAttack
	//	{
	//		attacker = base.gameObject,
	//		baseDamage = damageStat * blastDamageCoefficient,
	//		baseForce = blastForce,
	//		//bonusForce = blastBonusForce,
	//		crit = RollCrit(),
	//		falloffModel = BlastAttack.FalloffModel.None,
	//		procCoefficient = blastProcCoefficient,
	//		radius = blastRadius + 3f,
	//		position = position,
	//		attackerFiltering = AttackerFiltering.NeverHitSelf,
	//		impactEffect = EffectCatalog.FindEffectIndexFromPrefab(blastImpactEffectPrefab),
	//		teamIndex = base.teamComponent.teamIndex
	//	}.Fire();
	//}

	//public override InterruptPriority GetMinimumInterruptPriority()
	//{
	//	return InterruptPriority.Frozen;
	//}
}
