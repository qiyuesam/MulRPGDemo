using System;
using System.Collections.Generic;
using System.Globalization;
using Cinemachine;
using UnityEngine;

public sealed class JavaRoomClient : MonoBehaviour
{
    private static readonly CultureInfo WireCulture = CultureInfo.InvariantCulture;
    private static readonly Vector3 ArenaOrigin = new Vector3(0f, 60f, 0f);
    private static readonly int ComboId = Animator.StringToHash("ComboIndex");
    private static readonly int[] MovementStates =
    {
        Animator.StringToHash("Base Layer.Locomotion"),
        Animator.StringToHash("Base Layer.GreatSwordMoveStart"),
        Animator.StringToHash("Base Layer.GreatSwordRun"),
        Animator.StringToHash("Base Layer.GreatSwordMoveStop")
    };
    private const int RunPhase = 2;
    private const int RunCycleTicks = 37;
    private const double RunPlaybackScale = 0.8;
    private const float RunClipDuration = 0.73333335f;
    private const int SnapshotPlayerFields = 10;
    private const int PoseHistorySize = 8;
    private const int RenderDelayTicks = 3;
    private const float SoleClearance = 0.01f;
    private const float RunAirHeightOffset = 0.04f;
    // Sole points in the great sword model's foot and toe bone spaces, fitted to its skinned mesh.
    private static readonly (HumanBodyBones Bone, Vector3 Offset)[] SolePoints =
    {
        (HumanBodyBones.LeftFoot, new Vector3(0.13490f, 0.05135f, 0.01394f)),
        (HumanBodyBones.RightFoot, new Vector3(-0.13542f, -0.02084f, 0.04409f)),
        (HumanBodyBones.LeftToes, new Vector3(-0.06835f, 0.00005f, 0.02933f)),
        (HumanBodyBones.LeftToes, new Vector3(-0.00499f, -0.02735f, 0.02424f)),
        (HumanBodyBones.LeftToes, new Vector3(-0.06108f, -0.02516f, 0.00280f)),
        (HumanBodyBones.LeftToes, new Vector3(-0.04848f, -0.02503f, 0.04813f)),
        (HumanBodyBones.LeftToes, new Vector3(-0.02909f, -0.02731f, -0.04293f)),
        (HumanBodyBones.RightToes, new Vector3(0.00499f, 0.02735f, -0.02424f)),
        (HumanBodyBones.RightToes, new Vector3(0.06088f, 0.02460f, -0.03932f)),
        (HumanBodyBones.RightToes, new Vector3(-0.01129f, 0.02940f, 0.06085f))
    };
    private readonly Dictionary<int, Avatar> avatars = new Dictionary<int, Avatar>();
    private readonly List<int> removedIds = new List<int>();
    private JavaRoomConnection connection;
    private PlayerInputControls controls;
    private GameObject playerPrefab;
    private GameObject hiddenPlayer;
    private AnimatorOverrideController swordController;
    private Animator swordModel;
    private GameObject arena;
    private GameObject dummy;
    private Material floorMaterial;
    private Material dummyMaterial;
    private CinemachineFreeLook cameraRig;
    private Transform oldFollow;
    private Transform oldLookAt;
    private int playerId;
    private int tickRate;
    private float playbackSpeed;
    private int dummyHp;
    private float lastMessageAt;
    private float nextMoveAt;
    private long latestSnapshotTick;
    private double latestSnapshotTime;
    private double renderTick;
    private long moveSequence;
    private long attackSequence;
    private long lastAttackFeedback;
    private string status;
    private string attackFeedback;

    public bool IsJoiningOrJoined => connection != null;
    public bool IsJoined => playerId != 0;
    public GameObject LocalAvatar => avatars.TryGetValue(playerId, out Avatar avatar) ? avatar.Root : null;

    public void Join(string host, int port, GameObject prefab, GameObject previewPlayer)
    {
        if (connection != null)
            return;
        playerPrefab = prefab;
        WeaponData weapon = prefab != null
            ? prefab.GetComponent<Inventory>()?.Database?.GetItem(14) as WeaponData
            : null;
        swordController = weapon?.animatorOverride;
        swordModel = weapon?.characterModelPrefab;
        if (swordController == null || swordModel == null)
        {
            status = "The great sword needs a character model and animator override.";
            return;
        }

        hiddenPlayer = previewPlayer;
        lastMessageAt = Time.realtimeSinceStartup;
        status = "Connecting to Java server...";
        connection = new JavaRoomConnection(host, port);
    }

    public void Leave()
    {
        Stop("Disconnected.");
    }

    private void Stop(string message)
    {
        connection?.Dispose();
        connection = null;
        controls?.Dispose();
        controls = null;
        if (cameraRig != null && IsJoined)
        {
            cameraRig.Follow = oldFollow;
            cameraRig.LookAt = oldLookAt;
        }
        if (hiddenPlayer != null && IsJoined)
            hiddenPlayer.SetActive(true);
        hiddenPlayer = null;
        if (arena != null)
            Destroy(arena);
        if (floorMaterial != null)
            Destroy(floorMaterial);
        if (dummyMaterial != null)
            Destroy(dummyMaterial);
        avatars.Clear();
        latestSnapshotTick = 0;
        playerId = 0;
        moveSequence = 0;
        attackSequence = 0;
        lastAttackFeedback = 0;
        attackFeedback = null;
        status = message;
        if (isActiveAndEnabled)
            UIManager.Instance?.OpenNetworkPanel();
    }

    private void OnDestroy()
    {
        Stop(null);
    }

    private void Update()
    {
        if (connection == null)
            return;

        while (connection != null && connection.Incoming.TryDequeue(out string line))
        {
            lastMessageAt = Time.realtimeSinceStartup;
            try
            {
                Receive(line.Split(' '));
            }
            catch (Exception exception) when (exception is FormatException || exception is OverflowException ||
                exception is IndexOutOfRangeException)
            {
                Stop("The server sent an invalid room message.");
            }
        }
        if (connection == null)
            return;
        if (connection.Error != null || Time.realtimeSinceStartup - lastMessageAt > 6f)
        {
            Stop(connection.Error ?? "Java server timed out.");
            return;
        }
        if (!IsJoined)
            return;

        UpdateInput();
        if (latestSnapshotTick == 0)
            return;
        AdvanceRenderTick();
        foreach (Avatar avatar in avatars.Values)
            RenderAvatar(avatar);
    }

    private void AdvanceRenderTick()
    {
        double frameTicks = Time.unscaledDeltaTime * tickRate;
        double targetTick = latestSnapshotTick - RenderDelayTicks
            + (Time.unscaledTimeAsDouble - latestSnapshotTime) * tickRate;
        double drift = targetTick - (renderTick + frameTicks);
        double adjustment = Math.Min(0.05, Math.Max(-0.05, drift * 0.05));
        renderTick = Math.Min(latestSnapshotTick, Math.Max(latestSnapshotTick - PoseHistorySize,
            renderTick + frameTicks * (1 + adjustment)));
    }

    private void RenderAvatar(Avatar avatar)
    {
        List<AvatarPose> poses = avatar.Poses;
        while (poses.Count > 1 && poses[1].Tick <= renderTick)
            poses.RemoveAt(0);

        AvatarPose pose = poses[0];
        Vector3 position = pose.Position;
        Quaternion rotation = pose.Rotation;
        if (poses.Count > 1)
        {
            AvatarPose next = poses[1];
            float progress = (float)((renderTick - pose.Tick) / (next.Tick - pose.Tick));
            position = Vector3.Lerp(position, next.Position, progress);
            rotation = Quaternion.Slerp(rotation, next.Rotation, progress);
        }
        avatar.Root.transform.SetPositionAndRotation(position, rotation);
        UpdateAvatarAnimation(avatar, pose, Math.Max(0, renderTick - pose.Tick));
    }

    private void UpdateInput()
    {
        if (controls.Gameplay.ESC.triggered)
        {
            Leave();
            return;
        }
        Vector2 input = controls.Gameplay.Move.ReadValue<Vector2>();
        Vector3 move = new Vector3(input.x, 0f, input.y);
        Camera view = Camera.main;
        if (view != null)
        {
            Vector3 forward = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(view.transform.right, Vector3.up).normalized;
            move = forward * input.y + right * input.x;
        }
        if (Time.unscaledTime >= nextMoveAt)
        {
            nextMoveAt = Time.unscaledTime + 2f / tickRate;
            connection.Send(FormattableString.Invariant($"MOVE {++moveSequence} {move.x:F5} {move.z:F5}"));
        }
        if (controls.Gameplay.Fire.triggered && avatars.TryGetValue(playerId, out Avatar local))
        {
            Quaternion latestFacing = local.Poses[local.Poses.Count - 1].Rotation;
            Vector3 facing = move.sqrMagnitude > 0.001f ? move : latestFacing * Vector3.forward;
            float yaw = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg;
            connection.Send(FormattableString.Invariant($"ATTACK {++attackSequence} {yaw:F2}"));
        }
    }

    private void LateUpdate()
    {
        foreach (Avatar avatar in avatars.Values)
        {
            if (avatar.SoleBones == null || !avatar.Animator.isInitialized)
                continue;

            Transform model = avatar.Animator.transform;
            float groundY = avatar.Root.transform.position.y;
            float modelOffset = model.position.y - groundY;
            float leftSole = float.PositiveInfinity;
            float rightSole = float.PositiveInfinity;
            for (int i = 0; i < SolePoints.Length; i++)
            {
                var point = SolePoints[i];
                float y = avatar.SoleBones[i].TransformPoint(point.Offset).y - model.position.y;
                if (point.Bone == HumanBodyBones.LeftFoot || point.Bone == HumanBodyBones.LeftToes)
                    leftSole = Mathf.Min(leftSole, y);
                else
                    rightSole = Mathf.Min(rightSole, y);
            }

            // The arena is flat. Offset the animated mesh after evaluation while the avatar
            // root keeps the server's position.
            float lowestSole = Mathf.Min(leftSole, rightSole);
            float targetOffset = SoleClearance - lowestSole;
            float runWeight = GetRunPose(avatar.Animator, out float runPhase);
            if (runWeight > 0f)
            {
                // The root run clip plants the left foot across the loop seam and then the right.
                float leftWeight = GetFootSupport(runPhase, 0.10f);
                float rightWeight = GetFootSupport(runPhase, 0.58f);
                float runOffset = RunAirHeightOffset
                    + leftWeight * (SoleClearance - leftSole - RunAirHeightOffset)
                    + rightWeight * (SoleClearance - rightSole - RunAirHeightOffset);
                targetOffset = Mathf.Lerp(targetOffset, runOffset, runWeight);
            }
            targetOffset = Mathf.Max(targetOffset, -lowestSole);
            model.position += Vector3.up * (targetOffset - modelOffset);
        }
    }

    private static float GetRunPose(Animator animator, out float phase)
    {
        int runState = MovementStates[RunPhase];
        AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(0);
        bool running = current.fullPathHash == runState;
        phase = current.normalizedTime;
        if (!animator.IsInTransition(0))
            return running ? 1f : 0f;

        AnimatorStateInfo next = animator.GetNextAnimatorStateInfo(0);
        float blend = Mathf.SmoothStep(0f, 1f, animator.GetAnimatorTransitionInfo(0).normalizedTime);
        if (next.fullPathHash == runState)
        {
            phase = next.normalizedTime;
            return running ? 1f : blend;
        }

        return running ? 1f - blend : 0f;
    }

    private static float GetFootSupport(float phase, float center)
    {
        float distance = Mathf.Abs(Mathf.Repeat(phase - center + 0.5f, 1f) - 0.5f);
        return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.18f, distance));
    }

    private void Receive(string[] fields)
    {
        switch (fields[0])
        {
            case "WELCOME":
                if (IsJoined)
                    throw new FormatException();
                EnterArena(Integer(fields[1]), Integer(fields[2]), Number(fields[3]));
                break;
            case "STATE" when IsJoined:
                ApplySnapshot(fields);
                break;
            case "ACK" when IsJoined:
                ShowAttackFeedback(Long(fields[1]), fields[2]);
                break;
            case "RESULT" when IsJoined:
                if (Integer(fields[1]) == playerId)
                    ShowAttackFeedback(Long(fields[2]), fields[3]);
                dummyHp = Integer(fields[4]);
                break;
            case "ERROR":
                Stop(fields[1] == "FULL" ? "The Java room is full." : "Java server protocol mismatch.");
                break;
        }
    }

    private void EnterArena(int id, int rate, float speed)
    {
        if (id <= 0 || rate < 1 || rate > 120 || speed <= 0f || speed > 5f)
            throw new FormatException();
        playerId = id;
        tickRate = rate;
        playbackSpeed = speed;
        nextMoveAt = 0;
        cameraRig = FindObjectOfType<CinemachineFreeLook>();
        oldFollow = cameraRig != null ? cameraRig.Follow : null;
        oldLookAt = cameraRig != null ? cameraRig.LookAt : null;
        if (hiddenPlayer != null)
            hiddenPlayer.SetActive(false);

        arena = new GameObject("Java Arena");
        arena.transform.position = ArenaOrigin;
        GameObject floor = Primitive("Arena Floor", PrimitiveType.Cube, new Vector3(0, -0.25f, 0),
            new Vector3(16, 0.5f, 16), new Color(0.19f, 0.29f, 0.32f), out floorMaterial);
        floor.isStatic = true;
        dummy = Primitive("Training Dummy", PrimitiveType.Capsule, Vector3.up, Vector3.one,
            new Color(0.68f, 0.39f, 0.19f), out dummyMaterial);
        dummyHp = 100;
        controls = new PlayerInputControls();
        controls.Gameplay.Enable();
        status = null;
        UIManager.Instance?.CloseNetworkPanel();
    }

    private GameObject Primitive(string label, PrimitiveType shape, Vector3 position, Vector3 scale,
        Color color, out Material material)
    {
        GameObject instance = GameObject.CreatePrimitive(shape);
        instance.name = label;
        instance.transform.SetParent(arena.transform, false);
        instance.transform.localPosition = position;
        instance.transform.localScale = scale;
        Destroy(instance.GetComponent<Collider>());
        Renderer renderer = instance.GetComponent<Renderer>();
        material = renderer.material;
        material.color = color;
        return instance;
    }

    private void ApplySnapshot(string[] fields)
    {
        long tick = Long(fields[1]);
        int count = Integer(fields[3]);
        if (count < 1 || count > 8 || fields.Length != 4 + count * SnapshotPlayerFields)
            throw new FormatException();
        if (tick <= latestSnapshotTick)
            return;
        if (latestSnapshotTick == 0)
            renderTick = tick - RenderDelayTicks;
        latestSnapshotTick = tick;
        latestSnapshotTime = Time.unscaledTimeAsDouble;
        dummyHp = Integer(fields[2]);
        dummy.SetActive(dummyHp > 0);
        for (int offset = 4; offset < fields.Length; offset += SnapshotPlayerFields)
        {
            int id = Integer(fields[offset]);
            Vector3 position = ArenaOrigin + new Vector3(Number(fields[offset + 1]), 0f, Number(fields[offset + 2]));
            Quaternion rotation = Quaternion.Euler(0f, Number(fields[offset + 3]), 0f);
            int combo = Integer(fields[offset + 5]);
            long sequence = Long(fields[offset + 6]);
            long attackAge = Long(fields[offset + 7]);
            int motionPhase = Integer(fields[offset + 8]);
            long motionAge = Long(fields[offset + 9]);
            if (motionPhase < 0 || motionPhase >= MovementStates.Length || motionAge < 0 || motionAge > tick)
                throw new FormatException();
            if (!avatars.TryGetValue(id, out Avatar avatar))
            {
                avatar = CreateAvatar(id, position, rotation);
                avatars.Add(id, avatar);
            }
            if (avatar.Poses.Count == PoseHistorySize)
                avatar.Poses.RemoveAt(0);
            avatar.Poses.Add(new AvatarPose
            {
                Tick = tick,
                Position = position,
                Rotation = rotation,
                Combo = combo,
                AttackSequence = sequence,
                AttackAge = attackAge,
                MotionPhase = motionPhase,
                MotionAge = motionAge
            });
        }
        removedIds.Clear();
        foreach (KeyValuePair<int, Avatar> pair in avatars)
        {
            List<AvatarPose> poses = pair.Value.Poses;
            if (poses[poses.Count - 1].Tick != tick)
                removedIds.Add(pair.Key);
        }
        foreach (int id in removedIds)
        {
            Destroy(avatars[id].Root);
            avatars.Remove(id);
        }
    }

    private void UpdateAvatarAnimation(Avatar avatar, AvatarPose pose, double elapsedTicks)
    {
        Animator animator = avatar.Animator;
        int combo = pose.Combo;
        animator.SetInteger(ComboId, combo);
        animator.speed = combo > 0 ? playbackSpeed : pose.MotionPhase == RunPhase ? (float)RunPlaybackScale : 1f;

        // Apply one animation decision per avatar after draining the snapshots.
        if (combo > 0)
        {
            bool newAttack = avatar.PlayingAttackSequence != pose.AttackSequence || avatar.PlayingAttackState == 0;
            int state = newAttack
                ? Animator.StringToHash($"Base Layer.GreatSwordRootAttack{combo:00}")
                : avatar.PlayingAttackState;
            if (newAttack || animator.IsInTransition(0) || animator.GetCurrentAnimatorStateInfo(0).fullPathHash != state)
                animator.PlayInFixedTime(state, 0, (float)((pose.AttackAge + elapsedTicks) / tickRate) * playbackSpeed);
            avatar.PlayingAttackSequence = pose.AttackSequence;
            avatar.PlayingAttackState = state;
            return;
        }

        long motionStartTick = pose.Tick - pose.MotionAge;
        if (avatar.PlayingAttackState != 0 || avatar.PlayingMotionPhase != pose.MotionPhase ||
            avatar.PlayingMotionStartTick != motionStartTick)
        {
            double age = pose.MotionAge + elapsedTicks;
            float time = pose.MotionPhase switch
            {
                0 => 0f,
                RunPhase => (float)(age * RunPlaybackScale % RunCycleTicks / RunCycleTicks) * RunClipDuration,
                _ => (float)(age / tickRate)
            };
            animator.CrossFadeInFixedTime(MovementStates[pose.MotionPhase], 0.08f, 0, time);
            avatar.PlayingMotionPhase = pose.MotionPhase;
            avatar.PlayingMotionStartTick = motionStartTick;
        }
        avatar.PlayingAttackState = 0;
    }

    private Avatar CreateAvatar(int id, Vector3 position, Quaternion rotation)
    {
        var root = new GameObject($"Java Player {id}");
        root.transform.SetParent(arena.transform);
        root.transform.SetPositionAndRotation(position, rotation);
        Animator animator = Instantiate(swordModel, root.transform, false);
        animator.runtimeAnimatorController = swordController;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        if (animator.TryGetComponent(out RootMotionRelay relay))
            relay.enabled = false;
        if (id == playerId && cameraRig != null)
        {
            var target = new GameObject("CameraTarget");
            target.transform.SetParent(root.transform, false);
            target.transform.localPosition = playerPrefab.transform.Find("CameraTarget")?.localPosition ?? Vector3.up;
            cameraRig.Follow = target.transform;
            cameraRig.LookAt = target.transform;
            cameraRig.PreviousStateIsValid = false;
        }
        return new Avatar { Root = root, Animator = animator, SoleBones = FindSoleBones(animator) };
    }

    private static Transform[] FindSoleBones(Animator animator)
    {
        if (!animator.isHuman)
            return null;

        var bones = new Transform[SolePoints.Length];
        for (int i = 0; i < SolePoints.Length; i++)
        {
            bones[i] = animator.GetBoneTransform(SolePoints[i].Bone);
            if (bones[i] == null)
                return null;
        }
        return bones;
    }

    private void ShowAttackFeedback(long sequence, string response)
    {
        if (sequence < lastAttackFeedback)
            return;
        lastAttackFeedback = sequence;
        attackFeedback = response switch
        {
            "STARTED" => "Swing",
            "BUFFERED" => "Next swing queued",
            "HIT" => "Hit",
            "MISS" => "Miss",
            "EXPIRED" => "Queued swing expired",
            "UNAVAILABLE" => "Outside the attack window",
            _ => attackFeedback
        };
    }

    private void OnGUI()
    {
        if (IsJoined)
            GUI.Box(new Rect(16, 16, 246, 72), $"Training dummy  {dummyHp} / 100\n" +
                $"Players  {avatars.Count}     {attackFeedback ?? "WASD · Left click"}\nEsc  Leave room");
        else if (!string.IsNullOrEmpty(status))
            GUI.Box(new Rect(16, 16, 350, 29), status);
    }

    private static int Integer(string value) => int.Parse(value, WireCulture);
    private static long Long(string value) => long.Parse(value, WireCulture);
    private static float Number(string value)
    {
        float number = float.Parse(value, WireCulture);
        if (float.IsNaN(number) || float.IsInfinity(number))
            throw new FormatException();
        return number;
    }

    private sealed class Avatar
    {
        public GameObject Root;
        public Animator Animator;
        public Transform[] SoleBones;
        public readonly List<AvatarPose> Poses = new List<AvatarPose>(PoseHistorySize);
        public long PlayingAttackSequence;
        public int PlayingAttackState;
        public int PlayingMotionPhase;
        public long PlayingMotionStartTick;
    }

    private struct AvatarPose
    {
        public long Tick;
        public Vector3 Position;
        public Quaternion Rotation;
        public int Combo;
        public long AttackSequence;
        public long AttackAge;
        public int MotionPhase;
        public long MotionAge;
    }
}
