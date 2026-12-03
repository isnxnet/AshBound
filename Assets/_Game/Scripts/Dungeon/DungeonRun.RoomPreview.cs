#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ashbound.Dungeon
{
    public sealed partial class DungeonRun
    {
        public bool PreviewRoom(RoomTemplate template, int seed, int level, DoorSide arrival, bool showSurfaces)
        {
            if (!Application.isPlaying || World == null || Transitioning || Ended || StationOpen ||
                template == null || !template.Supports(arrival) || level < 0 || level >= World.levels.Length) return false;

            var graph = World.Generate(seed, level);
            var room = graph.Rooms.FirstOrDefault(node => node.Kind == template.kind &&
                node.Neighbors.Keys.All(template.Supports));
            if (room == null) return false;
            practice = true;
            room.Template = template;
            StartCoroutine(ReplacePreview(graph, room));
            return true;

            IEnumerator ReplacePreview(DungeonGraph preview, DungeonNode selected)
            {
                Warden?.Stop();
                yield return Travel(selected, arrival, () =>
                {
                    Warden = null;
                    BossDefeated = false;
                    RunSeed = seed;
                    SetFloor(World, level, preview);
                });
                view.DebugSurfaces = showSurfaces;
            }
        }
    }
}
#endif
