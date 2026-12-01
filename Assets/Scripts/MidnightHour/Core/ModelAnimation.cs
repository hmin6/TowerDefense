using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace MidnightHour
{
    /// <summary>
    /// Loops one animation clip on an imported model without needing an Animator Controller asset (Playables API).
    /// It picks the first clip whose name contains one of the preferred words (e.g. "Walk", "Fly", "Idle").
    /// Runs in game time, so it pauses with the game.
    /// </summary>
    public class ModelAnimation : MonoBehaviour
    {
        PlayableGraph graph;
        AnimationClipPlayable playable;
        float length;

        public static void Play(GameObject model, AnimationClip[] clips, params string[] preferred)
        {
            if (model == null || clips == null || clips.Length == 0) return;
            AnimationClip pick = null;
            foreach (var word in preferred)
            {
                foreach (var c in clips)
                    if (c != null && c.name.IndexOf(word, System.StringComparison.OrdinalIgnoreCase) >= 0) { pick = c; break; }
                if (pick != null) break;
            }
            if (pick == null) pick = clips[0];
            if (pick == null || pick.length <= 0f) return;

            var animator = model.GetComponentInChildren<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.applyRootMotion = false; // the path (or the pillar) decides where it is

            var anim = model.AddComponent<ModelAnimation>();
            anim.playable = AnimationPlayableUtilities.PlayClip(animator, pick, out anim.graph);
            anim.graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            anim.length = pick.length;
            anim.playable.SetTime(Random.value * pick.length); // so a crowd doesn't move in lockstep
        }

        void Update()
        {
            if (!graph.IsValid() || length <= 0f) return;
            double t = playable.GetTime();
            if (t >= length) playable.SetTime(t % length); // loop, whatever the clip's own import setting
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
