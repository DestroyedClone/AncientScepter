using Mono.Cecil.Cil;
using MonoMod.Cil;
using R2API;
using RoR2;
using RoR2.Projectile;
using RoR2.Skills;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;
using static AncientScepter.SkillUtil;

namespace AncientScepter
{
    public class ChefGlaze2 : ScepterSkill
    {
        public override SkillDef myDef { get; protected set; }

        public override string oldDescToken { get; protected set; }
        public override string newDescToken { get; protected set; }

        public override string overrideStr => "\n<color=#d299ff>SCEPTER: Doubled number of oil globs. Armor reduction from oil globs lasts longer and stacks.</color>";

        public override string targetBody => "ChefBody";

        public override SkillSlot targetSlot => SkillSlot.Special;

        public override int targetVariantIndex => 0;

        internal override void SetupAttributes()
        {
            var oldDef = Addressables.LoadAssetAsync<SkillDef>("a0ce8af9b1b079442a4e4fd3fbfbae61").WaitForCompletion();
            myDef = CloneSkillDef(oldDef);

            var nameToken = "ANCIENTSCEPTER_CHEF_GLAZENAME";
            newDescToken = "ANCIENTSCEPTER_CHEF_GLAZEDESC";
            oldDescToken = oldDef.skillDescriptionToken;
            var nameStr = "Lacquer";
            LanguageAPI.Add(nameToken, nameStr);

            myDef.skillName = $"{oldDef.skillName}Scepter";
            (myDef as ScriptableObject).name = myDef.skillName;
            myDef.skillNameToken = nameToken;
            myDef.skillDescriptionToken = newDescToken;
            myDef.icon = Assets.SpriteAssets.ChefGlaze2;

            ContentAddition.AddSkillDef(myDef);
        }

        internal override void LoadBehavior()
        {
            IL.EntityStates.Chef.Glaze.FireGrenade += IL_Glaze_FireGrenade;
            On.RoR2.GlobalEventManager.OnHitEnemy += GlobalEventManager_OnHitEnemy;
            On.EntityStates.Chef.Glaze.OnEnter += Glaze_OnEnter;
        }

        private void Glaze_OnEnter(On.EntityStates.Chef.Glaze.orig_OnEnter orig, EntityStates.Chef.Glaze self)
        {
            if (self.outer.commonComponents.characterBody.skillLocator.GetSkill(targetSlot)?.skillDef == myDef)
            {
                // >>>>>>>>>>>>>
                self.grenadeCount = -3;
            }
            orig(self);
        }

        private void GlobalEventManager_OnHitEnemy(On.RoR2.GlobalEventManager.orig_OnHitEnemy orig, GlobalEventManager self, DamageInfo damageInfo, GameObject victim)
        {
            orig(self, damageInfo, victim);
            // if bypassosp dmg type (yucky), attacker has a body, & body is a chef
            if ((damageInfo.damageType & DamageType.BypassOneShotProtection) == DamageType.BypassOneShotProtection && damageInfo.attacker && damageInfo.attacker.TryGetComponent(out CharacterBody body) && BodyCatalog.FindBodyIndex("ChefBody") == BodyCatalog.FindBodyIndex(body))
            {
                if (victim.TryGetComponent(out CharacterBody victimBody))
                {
                    victimBody.AddTimedBuff(AncientScepterMain.chefSuperWeakDebuff, 9f * damageInfo.procCoefficient);
                }
                EffectManager.SpawnEffect(HealthComponent.AssetReferences.permanentDebuffEffectPrefab, new EffectData
                {
                    origin = damageInfo.position,
                    scale = 4
                }, true);
            }
        }

        // Only the damage type differs from vanilla (BypassOneShotProtection marks it for GlobalEventManager_OnHitEnemy),
        // so swap just that instead of copying FireGrenade, which broke when 1.5.1 removed Glaze.projectileRay.
        private void IL_Glaze_FireGrenade(ILContext il)
        {
            ILCursor c = new ILCursor(il);
            if (c.TryGotoNext(x => x.MatchStfld<FireProjectileInfo>(nameof(FireProjectileInfo.damageTypeOverride))))
            {
                c.Emit(OpCodes.Ldarg_0);
                c.EmitDelegate<Func<DamageTypeCombo?, EntityStates.Chef.Glaze, DamageTypeCombo?>>((damageType, self) =>
                {
                    if (self.characterBody && self.characterBody.skillLocator.GetSkill(targetSlot)?.skillDef == myDef)
                    {
                        return new DamageTypeCombo(DamageType.BypassOneShotProtection, DamageTypeExtended.Generic, DamageSource.Special);
                    }
                    return damageType;
                });
            }
            else
            {
                AncientScepterMain._logger.LogError("ChefGlaze2: IL hook on Glaze.FireGrenade failed, Lacquer will act like vanilla Glaze.");
            }
        }

        internal override void UnloadBehavior()
        {
            
        }
    }
}
