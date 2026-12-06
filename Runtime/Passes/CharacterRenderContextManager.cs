using System.Collections.Generic;
using ArcToon.Behavior;

namespace ArcToon.Rendering.Universal
{
    // Global registry synchronizing active CharacterRenderContext components before rendering.
    public static class CharacterRenderContextManager
    {
        private static readonly HashSet<CharacterRenderContext> s_Contexts = new HashSet<CharacterRenderContext>();
        private static readonly List<CharacterRenderContext> s_ContextSnapshot = new List<CharacterRenderContext>(32);

        public static int RegisteredCount => s_Contexts.Count;

        public static void Register(CharacterRenderContext context)
        {
            if (context != null)
            {
                s_Contexts.Add(context);
            }
        }

        public static void Unregister(CharacterRenderContext context)
        {
            if (context != null)
            {
                s_Contexts.Remove(context);
            }
        }

        public static void SyncAllContexts()
        {
            if (s_Contexts.Count == 0)
            {
                return;
            }

            s_ContextSnapshot.Clear();
            foreach (CharacterRenderContext context in s_Contexts)
            {
                if (context != null)
                {
                    s_ContextSnapshot.Add(context);
                }
            }

            for (int i = 0; i < s_ContextSnapshot.Count; i++)
            {
                CharacterRenderContext context = s_ContextSnapshot[i];
                if (context != null && context.isActiveAndEnabled)
                {
                    context.SyncForRendering();
                }
            }
        }
    }
}
