using Microsoft.Xna.Framework.Audio;

public enum Sfx { Jump, Land, Hook, Attach, Gas }

// Placeholder sounds generated in code. To use files, replace Make(...) with
// Content.Load<SoundEffect>("name").
public class AudioSystem
{
    const int Rate = 22050;
    readonly Dictionary<Sfx, SoundEffect> sounds = new();
    readonly SoundEffectInstance wind;
    public float Volume = .5f;

    public AudioSystem()
    {
        try
        {
            //                   seconds, start Hz, end Hz, noise 0..1
            sounds[Sfx.Jump]   = Make(.12f, 260, 520, 0);
            sounds[Sfx.Land]   = Make(.15f, 110, 50, .4f);
            sounds[Sfx.Hook]   = Make(.10f, 900, 500, .3f);
            sounds[Sfx.Attach] = Make(.07f, 1400, 1200, .1f);
            sounds[Sfx.Gas]    = Make(.35f, 200, 100, .9f);
            wind = Make(2, 0, 0, 1, false).CreateInstance();
            wind.IsLooped = true;
            wind.Volume = 0;
            wind.Play();
        }
        catch (NoAudioHardwareException) { }
    }

    static SoundEffect Make(float seconds, float from, float to, float noise, bool fade = true)
    {
        var rng = new Random(1);
        var data = new byte[(int)(seconds * Rate) * 2];
        float phase = 0, smooth = 0;
        for (int i = 0; i < data.Length / 2; i++)
        {
            float t = i / (data.Length / 2f);
            phase += MathHelper.TwoPi * MathHelper.Lerp(from, to, t) / Rate;
            smooth += (rng.NextSingle() * 2 - 1 - smooth) * .25f;
            float s = MathF.Sin(phase) * (1 - noise) + smooth * 1.8f * noise;
            if (fade) s *= (1 - t) * MathF.Min(1, i / 100f);
            short v = (short)(Math.Clamp(s, -1, 1) * 12000);
            data[i * 2] = (byte)v;
            data[i * 2 + 1] = (byte)(v >> 8);
        }
        return new SoundEffect(data, Rate, AudioChannels.Mono);
    }

    public void Play(Sfx s)
    {
        if (sounds.TryGetValue(s, out var e)) e.Play(Volume, 0, 0);
    }

    public void SetWind(float speed)
    {
        if (wind != null) wind.Volume = Math.Clamp((speed - 12) / 80, 0, 1) * Volume;
    }
}
