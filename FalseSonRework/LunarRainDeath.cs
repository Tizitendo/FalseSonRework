using BepInEx;
using EntityStates;
using EntityStates.FalseSonBoss;
using EntityStates.PrimeMeridian;
using RoR2;
using System.Net.NetworkInformation;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;
using static RoR2.BlastAttack;

namespace FalseSonRework;

public class LunarRainDeath : BaseState
{
	public static GameObject chargePrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/LunarRainExplosionWarningVFX.prefab").WaitForCompletion();
	[Tooltip("How long the object will wait before exploding")]
	public const float chargeDuration = 2; //2
	public static GameObject explosionEffectPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/LunarRainExplosionVFX.prefab").WaitForCompletion();
	//public const float baseDamage = 20;
	public const float explosionRadius = 20; //15?
	//public const float explosionDamageCoefficient = 20;
	public const float explosionProcCoefficient = 1; //3
	public const float explosionForce = 5000;
	public const float vfxScale = 1;
	public const bool canRejectForce = false;
	public const string explosiveIndicatorSoundString = "Play_boss_falseson_skill3_lunarRain_Warning";

	public override void OnEnter()
	{
		base.OnEnter();
		if (base.teamComponent != null)
		{
			base.teamComponent.teamIndex = TeamIndex.Monster;
		}
		if ((bool)chargePrefab)
		{
			EffectData effectData = new EffectData
			{
				scale = explosionRadius,
				origin = base.transform.position
			};
			chargePrefab.transform.Find("Sphere").localScale = new Vector3(explosionRadius * 2, explosionRadius * 2, explosionRadius * 2);
			EffectManager.SpawnEffect(chargePrefab, effectData, transmit: false);
		}
		FlashEmission component = base.modelLocator.modelTransform.GetComponent<FlashEmission>();
		if ((bool)component)
		{
			component.StartFlash();
		}
		Util.PlaySound(explosiveIndicatorSoundString, base.gameObject);
	}

	public override void FixedUpdate()
	{
		base.FixedUpdate();
		if (base.fixedAge >= chargeDuration && NetworkServer.active)
		{
			Explode();
		}
	}

	public virtual void Explode()
	{
		if ((bool)base.modelLocator)
		{
			if ((bool)base.modelLocator.modelBaseTransform)
			{
				EntityState.Destroy(base.modelLocator.modelBaseTransform.gameObject);
			}
			if ((bool)base.modelLocator.modelTransform)
			{
				EntityState.Destroy(base.modelLocator.modelTransform.gameObject);
			}
		}
		if ((bool)explosionEffectPrefab)
		{
			EffectManager.SpawnEffect(explosionEffectPrefab, new EffectData
			{
				origin = base.transform.position,
				scale = vfxScale,
				rotation = base.transform.rotation
			}, transmit: true);
		}
		BlastAttack blastAttack = new BlastAttack();
		blastAttack.attacker = base.gameObject;
		blastAttack.damageColorIndex = DamageColorIndex.Item;
		blastAttack.baseDamage = base.characterBody.damage * Run.instance.teamlessDamageCoefficient;
		blastAttack.radius = explosionRadius;
		blastAttack.falloffModel = BlastAttack.FalloffModel.Linear;
		blastAttack.procCoefficient = explosionProcCoefficient;
		blastAttack.teamIndex = TeamIndex.Neutral;
		blastAttack.damageType = DamageType.LunarRuin;
		blastAttack.position = base.transform.position;
		blastAttack.baseForce = explosionForce;
		blastAttack.canRejectForce = canRejectForce;
		blastAttack.attackerFiltering = AttackerFiltering.NeverHitSelf;
		blastAttack.Fire();
		EntityState.Destroy(base.gameObject);
	}

	public override InterruptPriority GetMinimumInterruptPriority()
	{
		return InterruptPriority.Death;
	}
}
