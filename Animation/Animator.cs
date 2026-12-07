using OpenTK.Mathematics;

    public class Animator
    {
        private static List<Animator> animators = new();
        public Dictionary<string, AnimationClip> animations = new();
        public AnimationClip currentClip = null!;
        private AnimationClip? nextClip = null;
        private float currentTime = 0f;
        private float nextClipTime = 0f;

        // Crossfade state
        private float blendTime = 0f;
        private float blendDuration = 0f;

        public Armature armature = null!;

        public Animator(Armature? armature = null)
        {
            if (armature != null)
                this.armature = armature;
            animators.Add(this);
        }

        public static void Update()
        {
            foreach (Animator a in animators)
            {
                if (a.armature == null || a.currentClip == null)
                    continue;

                float dt = Time.deltaTime;

                // Advance current animation
                a.currentTime += dt;

                if (a.currentClip.loop)
                {
                    a.currentTime %= a.currentClip.duration;
                }
                else if (a.currentTime >= a.currentClip.duration)
                {
                    a.Stop();
                    continue;
                }

                // Normal animation playback
                if (a.nextClip == null)
                {
                    a.SampleClip(
                        a.currentClip,
                        a.currentTime,
                        out var pos,
                        out var rot,
                        out var scale
                    );

                    foreach (var joint in a.armature.joints)
                    {
                        joint.Value.Position = pos[joint.Key];
                        joint.Value.Rotation = rot[joint.Key];
                        joint.Value.Scale = scale[joint.Key];
                    }

                    continue;
                }

                // Advance next animation
                a.nextClipTime += dt;

                if (a.nextClip.loop)
                {
                    a.nextClipTime %= a.nextClip.duration;
                }
                else
                {
                    a.nextClipTime = Math.Min(
                        a.nextClipTime,
                        a.nextClip.duration
                    );
                }

                // Calculate blend factor
                a.blendTime += dt;

                float blendFactor = Math.Clamp(
                    a.blendTime / a.blendDuration,
                    0f,
                    1f
                );

                // Smoothstep
                blendFactor = blendFactor * blendFactor *
                            (3f - 2f * blendFactor);

                // Sample both animations
                a.SampleClip(
                    a.currentClip,
                    a.currentTime,
                    out var pos1,
                    out var rot1,
                    out var scale1
                );

                a.SampleClip(
                    a.nextClip,
                    a.nextClipTime,
                    out var pos2,
                    out var rot2,
                    out var scale2
                );

                // Blend poses
                foreach (var joint in a.armature.joints.Values)
                {
                    string name = joint.Name;

                    joint.Position = Vector3.Lerp(
                        pos1[name], pos2[name], blendFactor
                    );

                    joint.Rotation = Quaternion.Slerp(
                        rot1[name], rot2[name], blendFactor
                    );

                    joint.Scale = Vector3.Lerp(
                        scale1[name], scale2[name], blendFactor
                    );
                }

                // Finish crossfade
                if (blendFactor >= 1f)
                {
                    a.currentClip = a.nextClip;
                    a.currentTime = a.nextClipTime;

                    a.nextClip = null;
                    a.blendTime = 0f;
                    a.blendDuration = 0f;
                }
            }
        }

        public void Play(AnimationClip animation)
        {
            currentClip = animation;
            currentTime = 0f;
        }

        public void Stop()
        {
            currentClip = null!;
            currentTime = 0f;
            blendTime = 0f;
            nextClip = null;

            armature?.SetBindPose();
        }

        public void AddAnimation(string name, AnimationClip animation)
        {
            animations.Add(name, animation);
        }

        public void AddAnimation(SharpGLTF.Schema2.Animation animation)
        {
            List<KeyFrame> keyframes = new();
            float step = 1f / 30f;

            int frameCount = (int)Math.Ceiling(animation.Duration / step);

            for (int i = 0; i <= frameCount; i++)
            {
                float t = Math.Min(i * step, animation.Duration);

                var kf = new KeyFrame(t, armature);

                foreach (var channel in animation.Channels)
                {
                    var node = channel.TargetNode;
                    string boneName = node.Name;

                    var xform = node.GetLocalTransform(animation, t);

                    kf.positions[boneName] = new Vector3(
                        xform.Translation.X,
                        xform.Translation.Y,
                        xform.Translation.Z
                    );

                    kf.rotations[boneName] = new Quaternion(
                        xform.Rotation.X,
                        xform.Rotation.Y,
                        xform.Rotation.Z,
                        xform.Rotation.W
                    );

                    kf.scales[boneName] = new Vector3(
                        xform.Scale.X,
                        xform.Scale.Y,
                        xform.Scale.Z
                    );
                }

                keyframes.Add(kf);
            }
            animations[animation.Name] = new AnimationClip(animation.Duration, keyframes.ToArray());
        }

        private void SampleClip(AnimationClip clip, float time,
            out Dictionary<string, Vector3> positions,
            out Dictionary<string, Quaternion> rotations,
            out Dictionary<string, Vector3> scales)
        {
            positions = new();
            rotations = new();
            scales = new();

            KeyFrame first = clip.keyFrames[0];
            KeyFrame last = clip.keyFrames[^1];

            if (time <= first.timeStamp)
            {
                positions = first.positions;
                rotations = first.rotations;
                scales = first.scales;
                return;
            }

            if (time >= last.timeStamp)
            {
                positions = last.positions;
                rotations = last.rotations;
                scales = last.scales;
                return;
            }

            KeyFrame prev = first;
            KeyFrame next = last;

            for (int i = 1; i < clip.keyFrames.Length; i++)
            {
                if (clip.keyFrames[i].timeStamp >= time)
                {
                    prev = clip.keyFrames[i - 1];
                    next = clip.keyFrames[i];
                    break;
                }
            }

            float t = (time - prev.timeStamp) /
                    (next.timeStamp - prev.timeStamp);
            if (float.IsNaN(t)) t = 0f;

            foreach (var boneName in prev.positions.Keys)
            {
                positions[boneName] = Vector3.Lerp(prev.positions[boneName], next.positions[boneName], t);
                rotations[boneName] = Quaternion.Slerp(prev.rotations[boneName], next.rotations[boneName], t);
                scales[boneName] = Vector3.Lerp(prev.scales[boneName], next.scales[boneName], t);
            }
        }

        public void CrossFade(AnimationClip clip, float duration)
        {
            if (currentClip == clip) return;
            nextClip = clip;
            blendTime = 0f;
            nextClipTime = 0f;
            blendDuration = duration;
        }
    }