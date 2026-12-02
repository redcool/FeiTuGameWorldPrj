using FeiTuGameWorld.Combat.Death;
using NUnit.Framework;

namespace FeiTuGameWorld.EditorTests
{
    public sealed class DeathDecisionPolicyTests
    {
        [Test]
        public void BossChallenge_OffersRetryAndRetreatBothAvailable()
        {
            DeathDecisionContext context = new DeathDecisionContext(
                encounterMode: DeathEncounterMode.BossChallenge,
                isPilotingMech: false,
                highEntropyAlloyBalance: 0,
                fieldMechReviveAlloyCost: 50);

            DeathOptionAvailability[] options = DeathDecisionPolicy.EvaluateAvailableOptions(context);

            Assert.AreEqual(2, options.Length);
            Assert.AreEqual(DeathResolutionOption.RetryBossChallenge, options[0].Option);
            Assert.IsTrue(options[0].IsAvailable);
            Assert.AreEqual(DeathResolutionOption.RetreatAndLayLow, options[1].Option);
            Assert.IsTrue(options[1].IsAvailable);
        }

        [Test]
        public void FieldExploration_BlocksAlloyReviveWhenNotPilotingMech()
        {
            DeathDecisionContext context = new DeathDecisionContext(
                encounterMode: DeathEncounterMode.FieldExploration,
                isPilotingMech: false,
                highEntropyAlloyBalance: 200,
                fieldMechReviveAlloyCost: 50);

            Assert.IsFalse(DeathDecisionPolicy.IsOptionSelectable(context, DeathResolutionOption.ReviveOnSpotWithAlloy));
            Assert.IsTrue(DeathDecisionPolicy.IsOptionSelectable(context, DeathResolutionOption.ReturnToBaseRescue));
        }

        [Test]
        public void FieldExploration_BlocksAlloyReviveWhenAlloyInsufficientEvenInMech()
        {
            DeathDecisionContext context = new DeathDecisionContext(
                encounterMode: DeathEncounterMode.FieldExploration,
                isPilotingMech: true,
                highEntropyAlloyBalance: 30,
                fieldMechReviveAlloyCost: 50);

            Assert.IsFalse(DeathDecisionPolicy.IsOptionSelectable(context, DeathResolutionOption.ReviveOnSpotWithAlloy));
            Assert.IsTrue(DeathDecisionPolicy.IsOptionSelectable(context, DeathResolutionOption.ReturnToBaseRescue));
        }

        [Test]
        public void FieldExploration_AllowsAlloyReviveWhenPilotingMechWithEnoughAlloy()
        {
            DeathDecisionContext context = new DeathDecisionContext(
                encounterMode: DeathEncounterMode.FieldExploration,
                isPilotingMech: true,
                highEntropyAlloyBalance: 50,
                fieldMechReviveAlloyCost: 50);

            Assert.IsTrue(DeathDecisionPolicy.IsOptionSelectable(context, DeathResolutionOption.ReviveOnSpotWithAlloy));
            Assert.IsTrue(DeathDecisionPolicy.IsOptionSelectable(context, DeathResolutionOption.ReturnToBaseRescue));
        }
    }
}
