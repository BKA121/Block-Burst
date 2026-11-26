using UnityEngine;

namespace BlockBurst.Game.Audio
{
    /// <summary>Phát âm thanh ngắn bằng một nhóm nguồn âm đặt sẵn.</summary>
    public sealed class AudioPlayer : MonoBehaviour
    {
        [Tooltip("Số âm thanh phát được cùng lúc bằng số nguồn âm")]
        [SerializeField] AudioSource[] sources;

        int _next;

        public void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null) return;
            var source = sources[_next];
            _next = (_next + 1) % sources.Length;
            source.clip = clip;
            source.volume = volume;
            source.pitch = pitch;
            source.Play();
        }

        public void PlayOne(AudioClip[] clips, float volume = 1f)
        {
            if (clips == null || clips.Length == 0) return;
            Play(clips[Random.Range(0, clips.Length)], volume);
        }
    }
}
