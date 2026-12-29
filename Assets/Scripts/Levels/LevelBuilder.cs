using UnityEngine;

namespace BlackHoleGame
{
    // Turns a LevelConfig into objects on the scene.
    public static class LevelBuilder
    {
        // Puts the blocks one above another and returns the height of the finish.
        public static float Build(LevelConfig level, float startY, Transform parent)
        {
            float y = startY + level.gap;
            foreach (BlockConfig block in level.blocks)
            {
                Transform blockRoot = new GameObject(block.name).transform;
                blockRoot.SetParent(parent, false);
                blockRoot.position = new Vector3(0f, y, 0f);

                foreach (ObstaclePlacement placement in block.obstacles) Place(placement, blockRoot);
                y += block.height + level.gap;
            }
            return y;
        }

        private static void Place(ObstaclePlacement placement, Transform blockRoot)
        {
            // The empty root moves and rotates, the obstacle is just attached to it.
            Transform root = new GameObject(placement.prefab.name).transform;
            root.SetParent(blockRoot, false);
            root.localPosition = placement.position;
            root.localRotation = Quaternion.Euler(0f, 0f, placement.rotation);

            if (placement.motion.IsMoving) root.gameObject.AddComponent<ObstacleMotion>().Setup(placement.motion);

            Object.Instantiate(placement.prefab, root, false);
        }
    }
}
