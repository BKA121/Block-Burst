using System;
using UnityEngine;

namespace BlockBurst.Game.Views
{
    /// <summary>Material của một màu.</summary>
    [Serializable]
    public struct ColorSet
    {
        public Material block;
        public Material ball;
        public Material box;
        public Material boxHoles;
        /// <summary>Màu cho hiệu ứng và chữ.</summary>
        public Color tint;
    }

    /// <summary>
    /// Những thứ được tạo ra khi đang chơi: prefab, material theo màu và âm thanh.
    /// Khung cảnh và UI đặt sẵn trong scene.
    /// </summary>
    public sealed class ThemeConfig : ScriptableObject
    {
        [Header("Prefab dùng qua pool")]
        public BlockView block;
        public BallView ball;
        public BoxView collectBox;
        public EffectView burstEffect;
        public EffectView sparkEffect;
        [Tooltip("Chớp sáng, vòng xung kích và tia lửa tại điểm va chạm")]
        public EffectView impactEffect;
        [Tooltip("Quầng sáng tại điểm va chạm khi block vỡ")]
        public EffectView glowEffect;

        [Header("Ô nền, lát theo cỡ board của level")]
        public Transform tile;

        [Header("Hình block theo cỡ: 1x1, 2x1, 1x2, 2x2")]
        public Mesh[] blockMeshes;

        [Header("Cơ chế đặc biệt")]
        [Tooltip("Lớp băng bọc block đóng băng")]
        public Material iceShell;
        [Tooltip("Mảnh băng văng ra khi nứt, vỡ")]
        public EffectView iceEffect;
        public Color iceTint = new Color(0.7f, 0.9f, 1f);
        [Tooltip("Thân vỏ bí ẩn, cũng là mảnh văng ra khi vỏ vỡ")]
        public Material mysteryShell;
        [Tooltip("Lớp vết nứt hiện trên vỏ trước khi vỡ")]
        public Material shellCracks;
        public Color shellTint = new Color(0.6f, 0.5f, 1f);
        [Tooltip("Chớp sáng dọc khe khi block tách")]
        public EffectView splitEffect;
        [Tooltip("Khói xám khi block rác vỡ")]
        public EffectView smokeEffect;

        [Header("Màu, cùng thứ tự BallColor: vàng, xanh dương, hồng, xanh lá, rác, tím, cam")]
        public ColorSet[] colors;

        [Header("Âm thanh")]
        public AudioClip buttonSound;
        public AudioClip tapSound;
        public AudioClip deniedSound;
        public AudioClip[] burstSounds;
        public AudioClip[] beltSounds;
        public AudioClip arrowSound;
        public AudioClip collectSound;
        public AudioClip boxSound;
        public AudioClip winSound;
        public AudioClip iceCrackSound;
        public AudioClip iceBreakSound;
        public AudioClip shellSound;
        public AudioClip revealSound;
        public AudioClip splitSound;

        public ColorSet Colors(int color) => colors[color];

        public Mesh BlockMesh(int width, int height) => blockMeshes[(height - 1) * 2 + width - 1];
    }
}
