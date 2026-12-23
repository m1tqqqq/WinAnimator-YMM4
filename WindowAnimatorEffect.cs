using System.ComponentModel.DataAnnotations;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Controls;
using YukkuriMovieMaker.Exo;
using YukkuriMovieMaker.Player.Video;
using YukkuriMovieMaker.Plugin.Effects;

namespace WindowAnimator;

public enum AnimationVersion
{
    [Display(Name = "Windows Vista/7")] WindowsVista7 = 0,
    [Display(Name = "Windows 8.x")] Windows8x = 1,
    [Display(Name = "Windows 10 Beta (v1)")] Windows10BetaV1 = 2,
    [Display(Name = "Windows 10 Beta (v2)")] Windows10BetaV2 = 3,
    [Display(Name = "Windows 10")] Windows10 = 4,
    [Display(Name = "Windows 11")] Windows11 = 5,
    [Display(Name = "KDE Plasma")] KdePlasma = 6,
}

[VideoEffect("Window Animator", ["アニメーション"], ["window", "dwm", "kde"], IsAviUtlSupported = false)]
public class WindowAnimatorEffect : VideoEffectBase
{
    public override string Label => "Window Animator";

    [Display(Name = "Version")]
    [EnumComboBox]
    public AnimationVersion Version { get => version; set => Set(ref version, value); }
    AnimationVersion version = AnimationVersion.WindowsVista7;

    [Display(Name = "Open Duration (ms)")]
    [AnimationSlider("F0", "ms", 0, 1000)]
    public Animation OpenDurationMs { get; } = new(250, 0, 1000);

    [Display(Name = "Close Duration (ms)")]
    [AnimationSlider("F0", "ms", 0, 1000)]
    public Animation CloseDurationMs { get; } = new(175, 0, 1000);

    public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex, ExoOutputDescription exoOutputDescription) => [];

    public override IVideoEffectProcessor CreateVideoEffect(IGraphicsDevicesAndContext devices)
        => new WindowAnimatorProcessor(devices, this);

    protected override IEnumerable<IAnimatable> GetAnimatables() => [OpenDurationMs, CloseDurationMs];
}
