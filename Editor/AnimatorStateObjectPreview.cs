using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Moths.Animations
{
    using State = UnityEditor.Animations.AnimatorState;

    [CustomPreview(typeof(State))]
    public class AnimatorStateObjectPreview : ObjectPreview
    {
        Editor _preview;
        EntityId _animationClipId;

        public override void Initialize(Object[] targets)
        {
            base.Initialize(targets);

            if (targets.Length > 1 || Application.isPlaying) return;

            AnimationClip clip = GetAnimationClip(target as State);
            if (clip != null)
            {
                CreateClipPreview(clip);
            }
        }

        private void CreateClipPreview(AnimationClip clip)
        {
            _preview = Editor.CreateEditor(clip);
            _animationClipId = clip.GetEntityId();
            FixPreviewTimeRange(_preview, clip);
        }

        private static void FixPreviewTimeRange(Editor clipEditor, AnimationClip clip)
        {
            if (clipEditor == null || clip == null) return;

            // Access AnimationClipEditor.m_AvatarPreview -> timeControl -> stopTime
            var avatarPreviewField = clipEditor.GetType().GetField(
                "m_AvatarPreview",
                BindingFlags.Instance | BindingFlags.NonPublic
            );
            var avatarPreview = avatarPreviewField?.GetValue(clipEditor);
            if (avatarPreview == null) return;

            var timeControlField = avatarPreview.GetType().GetField(
                "timeControl",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
            );
            var timeControl = timeControlField?.GetValue(avatarPreview);
            if (timeControl == null) return;

            var stopTimeField = timeControl.GetType().GetField(
                "stopTime",
                BindingFlags.Instance | BindingFlags.Public
            );
            stopTimeField?.SetValue(timeControl, clip.length);
        }

        public override void Cleanup()
        {
            base.Cleanup();
            CleanupPreviewEditor();
        }

        public override bool HasPreviewGUI()
        {
            return GetAnimationClip(target as State) != null;
        }

        public override void OnInteractivePreviewGUI(Rect r, GUIStyle background)
        {
            base.OnInteractivePreviewGUI(r, background);

            var currentClip = GetAnimationClip(target as State);
            if (currentClip != null && currentClip.GetEntityId() != _animationClipId)
            {
                CleanupPreviewEditor();
                CreateClipPreview(currentClip);
                return;
            }
            else if (!currentClip)
            {
                CleanupPreviewEditor();
                return;
            }

            if (_preview != null && _preview.HasPreviewGUI())
            {
                // Ensure stopTime stays synced if Unity resets it on first OnInteractivePreviewGUI init
                FixPreviewTimeRange(_preview, currentClip);
                _preview.OnInteractivePreviewGUI(r, background);
            }
        }

        private AnimationClip GetAnimationClip(State state) => state?.motion as AnimationClip;

        private void CleanupPreviewEditor()
        {
            if (_preview != null)
            {
                Object.DestroyImmediate(_preview);
                _preview = null;
                _animationClipId = default;
            }
        }
    }
}