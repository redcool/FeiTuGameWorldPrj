using BoxSouls;
using FeiTuGameWorld.Combat;
using FeiTuGameWorld.Combat.Enemies;
using NUnit.Framework;

namespace FeiTuGameWorld.EditorTests
{
    public sealed class EnemyStateDecisionCalculatorTests
    {
        [Test]
        public void CombatDamageCalculator_ComputesPositiveDamageAndNeverHeals()
        {
            CharacterStats strongAttacker = new CharacterStats { attack = 30, impale = 5 };
            CharacterStats weakDefender = new CharacterStats { defence = 10 };
            Assert.AreEqual(25, CombatDamageCalculator.CalculateDamage(strongAttacker, weakDefender));

            CharacterStats weakAttacker = new CharacterStats { attack = 2, impale = 0 };
            CharacterStats armoredDefender = new CharacterStats { defence = 50 };
            Assert.AreEqual(1, CombatDamageCalculator.CalculateDamage(weakAttacker, armoredDefender));
        }

        [Test]
        public void Idle_TransitionsToChaseWhenTargetEntersDetectionRadius()
        {
            EnemyStateEvaluationInput input = CreateInput(
                currentState: EnemyCombatState.Idle,
                elapsedSeconds: 0.2f,
                hasAliveTarget: true,
                distanceToTarget: 10f);

            Assert.AreEqual(EnemyCombatState.Chase, EnemyStateDecisionCalculator.EvaluateNextState(input));
        }

        [Test]
        public void Chase_TransitionsThroughWindupActiveRecoveryBackToChase()
        {
            EnemyCombatState windupState = EnemyStateDecisionCalculator.EvaluateNextState(CreateInput(
                currentState: EnemyCombatState.Chase,
                elapsedSeconds: 0.1f,
                hasAliveTarget: true,
                distanceToTarget: 2.0f));
            Assert.AreEqual(EnemyCombatState.AttackWindup, windupState);

            EnemyCombatState activeState = EnemyStateDecisionCalculator.EvaluateNextState(CreateInput(
                currentState: EnemyCombatState.AttackWindup,
                elapsedSeconds: 0.70f,
                hasAliveTarget: true,
                distanceToTarget: 2.0f));
            Assert.AreEqual(EnemyCombatState.AttackActive, activeState);

            EnemyCombatState recoveryState = EnemyStateDecisionCalculator.EvaluateNextState(CreateInput(
                currentState: EnemyCombatState.AttackActive,
                elapsedSeconds: 0.25f,
                hasAliveTarget: true,
                distanceToTarget: 2.0f));
            Assert.AreEqual(EnemyCombatState.AttackRecovery, recoveryState);

            EnemyCombatState resumeChaseState = EnemyStateDecisionCalculator.EvaluateNextState(CreateInput(
                currentState: EnemyCombatState.AttackRecovery,
                elapsedSeconds: 0.90f,
                hasAliveTarget: true,
                distanceToTarget: 5.0f));
            Assert.AreEqual(EnemyCombatState.Chase, resumeChaseState);
        }

        [Test]
        public void Chase_ReturnsToIdleWhenTargetEscapesLoseRadius()
        {
            EnemyCombatState nextState = EnemyStateDecisionCalculator.EvaluateNextState(CreateInput(
                currentState: EnemyCombatState.Chase,
                elapsedSeconds: 1.0f,
                hasAliveTarget: true,
                distanceToTarget: 25f));

            Assert.AreEqual(EnemyCombatState.Idle, nextState);
        }

        [Test]
        public void Dead_NeverTransitionsToAnotherState()
        {
            EnemyCombatState nextState = EnemyStateDecisionCalculator.EvaluateNextState(CreateInput(
                currentState: EnemyCombatState.Dead,
                elapsedSeconds: 10f,
                hasAliveTarget: true,
                distanceToTarget: 1f));

            Assert.AreEqual(EnemyCombatState.Dead, nextState);
        }

        private static EnemyStateEvaluationInput CreateInput(
            EnemyCombatState currentState,
            float elapsedSeconds,
            bool hasAliveTarget,
            float distanceToTarget)
        {
            return new EnemyStateEvaluationInput(
                currentState: currentState,
                stateElapsedSeconds: elapsedSeconds,
                hasAliveTarget: hasAliveTarget,
                distanceToTargetMeters: distanceToTarget,
                reachedPatrolDestination: false,
                detectionRadiusMeters: 14f,
                loseTargetRadiusMeters: 22f,
                attackRangeMeters: 2.4f,
                patrolWaitSeconds: 1.6f,
                attackWindupSeconds: 0.65f,
                attackActiveSeconds: 0.20f,
                attackRecoverySeconds: 0.85f,
                staggerDurationSeconds: 0.45f);
        }
    }
}
