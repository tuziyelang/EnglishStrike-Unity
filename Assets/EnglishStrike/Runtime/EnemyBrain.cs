using UnityEngine;
using UnityEngine.AI;

namespace EnglishStrike
{
    [RequireComponent(typeof(Health), typeof(NavMeshAgent))]
    public sealed class EnemyBrain : MonoBehaviour
    {
        public enum State { Patrol, Chase, Attack, Dodge, Hit, Dead }
        public enum Kind { Sentry, Drone }
        public string stableId;
        public bool routeCombatant;
        public Kind kind;
        public Transform visual, muzzle;
        public Vector3[] patrol;
        public float detectionRange = 21, attackRange = 13, shotDamage = 6;
        public AudioSource sound;
        public AudioClip shotClip;
        public State CurrentState { get; private set; }
        NavMeshAgent agent;
        Health health, playerHealth;
        Transform player;
        int patrolIndex;
        float shotAt, recoverAt, dodgeAt, thinkAt, lastSeen;
        Vector3 lastPosition, visualBase;
        bool canSee;
        bool listeningMode;
        public bool ConfigureListeningPatrol(Vector3 centre)
        {
            listeningMode = true;
            agent = GetComponent<NavMeshAgent>(); health = GetComponent<Health>();
            health.Restore(health.maximum);
            if (!NavMesh.SamplePosition(centre, out var spawn, 1.5f, NavMesh.AllAreas) || !agent.Warp(spawn.position)) return false;
            if (!NavMesh.SamplePosition(spawn.position + new Vector3(-1, 0, .5f), out var left, .6f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(spawn.position + new Vector3(1, 0, -.5f), out var right, .6f, NavMesh.AllAreas)) return false;
            patrol = new[] { left.position, right.position };
            agent.speed = 2.2f; agent.stoppingDistance = .2f; agent.isStopped = false;
            agent.SetDestination(patrol[0]);
            return true;
        }
        void Awake()
        {
            agent = GetComponent<NavMeshAgent>(); health = GetComponent<Health>();
            health.Damaged += OnDamaged; health.Died += OnDied;
            if (visual) visualBase = visual.localPosition;
            var mount = GetComponent<UI.EnemyMountPoint>();
            if (!mount) mount = gameObject.AddComponent<UI.EnemyMountPoint>();
            mount.Initialize(visual);
        }
        void Start()
        {
            var session = GameSession.Current;
            if (!session) { Debug.LogError("Missing session"); enabled = false; return; }
            player = session.player.transform; playerHealth = session.player.GetComponent<Health>();
            string saveId = routeCombatant ? session.RouteSaveId(stableId) : stableId;
            if (!listeningMode && session.Data.defeated.Contains(saveId)) { gameObject.SetActive(false); return; }
            shotAt = Time.time + Random.Range(.7f, 1.7f);
            dodgeAt = Time.time + Random.Range(2, 4);
            CurrentState = State.Patrol;
            if (!agent.isOnNavMesh) { Debug.LogError("Enemy is not on the baked NavMesh: " + stableId); enabled = false; }
        }
        void Update()
        {
            if (Time.timeScale == 0 || !player || health.Dead || playerHealth.Dead || !agent.isOnNavMesh) return;
            if (visual && kind == Kind.Drone) visual.localPosition = visualBase + Vector3.up * Mathf.Sin(Time.time * 3 + transform.position.x) * .12f;
            if (listeningMode)
            {
                CurrentState = State.Patrol; agent.isStopped = false;
                if (!agent.pathPending && agent.remainingDistance < .3f) patrolIndex = (patrolIndex + 1) % patrol.Length;
                agent.SetDestination(patrol[patrolIndex]);
                return;
            }
            if (Time.time < recoverAt) { CurrentState = State.Hit; agent.isStopped = true; return; }
            if (Time.time < thinkAt) return;
            thinkAt = Time.time + .12f;
            Vector3 eye = transform.position + Vector3.up * (kind == Kind.Drone ? 1.9f : 1.35f);
            Vector3 target = player.position + Vector3.up * 1.05f;
            float distance = Vector3.Distance(eye, target);
            canSee = distance < detectionRange && Physics.Raycast(eye, (target - eye).normalized, out var seen, detectionRange,
                (1 << 0) | (1 << 8), QueryTriggerInteraction.Ignore) && seen.collider.GetComponentInParent<FpsMotor>() != null;
            if (canSee) { lastSeen = Time.time; lastPosition = player.position; }
            if (CurrentState == State.Dodge && agent.remainingDistance > .5f && !agent.pathPending)
            { agent.isStopped = false; if (canSee) Shoot(eye, target); return; }
            if (canSee && distance <= attackRange)
            {
                CurrentState = State.Attack; agent.isStopped = true;
                Vector3 facing = target - transform.position; facing.y = 0;
                if (facing.sqrMagnitude > .01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(facing), .5f);
                Shoot(eye, target);
                if (Time.time >= dodgeAt)
                {
                    Vector3 side = transform.right * (Random.value > .5f ? 1 : -1);
                    if (NavMesh.SamplePosition(transform.position + side * 3, out var point, 1.5f, NavMesh.AllAreas) &&
                        !NavMesh.Raycast(transform.position, point.position, out _, NavMesh.AllAreas))
                    { CurrentState = State.Dodge; agent.isStopped = false; agent.SetDestination(point.position); }
                    dodgeAt = Time.time + Random.Range(1.8f, 3.5f);
                }
            }
            else if (canSee || Time.time - lastSeen < 4 && lastSeen > 0)
            {
                CurrentState = State.Chase; agent.isStopped = false; agent.stoppingDistance = 6;
                agent.SetDestination(lastPosition);
            }
            else
            {
                CurrentState = State.Patrol; agent.isStopped = false; agent.stoppingDistance = .25f;
                if (patrol != null && patrol.Length > 0)
                {
                    if (!agent.pathPending && agent.remainingDistance < .6f) patrolIndex = (patrolIndex + 1) % patrol.Length;
                    agent.SetDestination(patrol[patrolIndex]);
                }
            }
        }
        void Shoot(Vector3 eye, Vector3 target)
        {
            if (Time.time < shotAt) return;
            shotAt = Time.time + (kind == Kind.Drone ? .9f : .7f) + Random.Range(0, .35f);
            // Slight spread gives moving players a useful evasion opportunity.
            Vector3 direction = (target - eye + new Vector3(Random.Range(-.3f, .3f), Random.Range(-.15f, .15f), 0)).normalized;
            Vector3 end = eye + direction * attackRange;
            if (Physics.Raycast(eye, direction, out var hit, attackRange, (1 << 0) | (1 << 8), QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                hit.collider.GetComponentInParent<FpsMotor>()?.GetComponent<Health>().Hit(shotDamage);
            }
            CombatFx.Current?.Trace(muzzle ? muzzle.position : eye, end, new Color(1, .27f, .1f));
            if (sound && shotClip) sound.PlayOneShot(shotClip, FpsMotor.EffectsVolume * .45f);
        }
        void OnDamaged(float amount)
        {
            recoverAt = Time.time + .14f;
            lastSeen = Time.time;
            if (player) lastPosition = player.position;
        }
        void OnDied()
        {
            if (listeningMode) { health.Restore(health.maximum); return; }
            CurrentState = State.Dead;
            if (agent.isOnNavMesh) agent.isStopped = true;
            foreach (var collider in GetComponentsInChildren<Collider>()) collider.enabled = false;
            CombatFx.Current?.Impact(transform.position + Vector3.up, Vector3.up);
            GameSession.Current?.Defeated(stableId, routeCombatant);
            gameObject.SetActive(false);
        }
        void OnDestroy() { if (health) { health.Damaged -= OnDamaged; health.Died -= OnDied; } }
    }
}
