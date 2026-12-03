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
        public Material fogMaterial;
        public Material lightShaftMaterial;
        public VolumeProfile volumeProfile;
        public VisualQualitySettings qualitySettings;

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

        [Header("Walkways")]
        public Sprite ironWalkway;
        public Sprite timberWalkway;
        public Sprite walkwayPost;

        [Header("Parallax Layers")]
        public Sprite parallaxFar;
        public Sprite parallaxMid;
        public Sprite[] parallaxLayers;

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

        [Header("Milestone 9B-9F Dense Props & Atmosphere")]
        public Sprite contactShadow;
        public Sprite lightShaftSprite;
        public Sprite fogStripSprite;
        public Sprite fogWispSprite;
        public Sprite[] heavyChains;
        public Sprite[] hangingProps;
        public Sprite[] wallStructures;
        public Sprite[] wallDecals;
        public Sprite[] clutterProps;
        public Sprite[] doorGateFrames;
        public Sprite[] merchantNpcFrames;
        public Sprite merchantCounter;
        public Sprite mistVeil;
        public Material mistMaterial;
        public Material moteMaterial;
        public Sprite impactShard;
        public UnityEngine.Rendering.Universal.Light2D normalMappedTorch;
        public Sprite[] vfxCombatExtra;
        public Sprite[] relicVfxSprites;
    }
}
