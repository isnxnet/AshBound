using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

namespace Ashbound.Visuals
{
    [CreateAssetMenu(menuName = "Ashbound/Environment Visual Style", fileName = "PrisonEnvironmentStyle")]
    public sealed class PrisonEnvironmentStyle : ScriptableObject
    {
        [Header("Materials & Post-Processing")]
        public Material litTerrainMaterial;
        public Material litSpriteMaterial;
        public Material emissiveSpriteMaterial;
        public Material particleAdditiveMaterial;
        public Material particleAlphaMaterial;
        public VolumeProfile volumeProfile;

        [Header("Modular 32x32 Tiles")]
        public TileBase[] topTiles;
        public TileBase topLeftTile;
        public TileBase topRightTile;
        public TileBase[] bodyTiles;
        public TileBase[] coreTiles;
        public TileBase[] underTiles;
        public TileBase wallLeftTile;
        public TileBase wallRightTile;
        public Sprite slabSprite;

        [Header("Parallax Layers")]
        public Sprite parallaxFar;
        public Sprite parallaxMid;

        [Header("Architectural & Room Props")]
        public Sprite pillarColumn;
        public Sprite cellDoorBg;
        public Sprite chainLong;
        public Sprite chainShort;
        public Sprite fgChain;
        public Sprite torchSconce;
        public Sprite[] torchFlames;
        public Sprite brazier;
        public Sprite bannerTattered;
        public Sprite bannerWarden;
        public Sprite[] rubble;
    }
}
