using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>What the game draws: the team's kit art when it has the picture, otherwise the procedural stand-in.</summary>
    public static class GameArt
    {
        public static Sprite Item(string id, int level) => KitArt.Item(id, level) ?? ProceduralArt.Item(id);
        public static Sprite Enemy(char code) => KitArt.Enemy(code) ?? ProceduralArt.Enemy(code);
        public static Sprite EnemyFlash(char code) => KitArt.EnemyFlash(code) ?? ProceduralArt.Silhouette(code);
        public static bool HasKitItem(string id) => KitArt.HasItem(id);
        public static bool HasKitDoggo => KitArt.DoggoIdle(0) != null && KitArt.DoggoThrow(0) != null;
    }
}
