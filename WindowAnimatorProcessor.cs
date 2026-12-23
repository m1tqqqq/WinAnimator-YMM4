using Vortice.Direct2D1;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Player.Video;

namespace WindowAnimator;

internal sealed class WindowAnimatorProcessor : IVideoEffectProcessor
{
    readonly IGraphicsDevicesAndContext devices;
    readonly WindowAnimatorEffect item;
    readonly Vortice.Direct2D1.Effects.Transform3D transform;
    readonly ID2D1Image transformed;
    ID2D1Image? input;
    bool use3D;

    // Без 3D віддаємо вхід як є: жодного зайвого ресемплінгу
    public ID2D1Image Output => use3D ? transformed
        : input ?? throw new InvalidOperationException("Input is not set.");

    public WindowAnimatorProcessor(IGraphicsDevicesAndContext devices, WindowAnimatorEffect item)
    {
        this.devices = devices;
        this.item = item;
        transform = new Vortice.Direct2D1.Effects.Transform3D(devices.DeviceContext);
        transformed = transform.Output;
    }

    public void SetInput(ID2D1Image? input)
    {
        this.input = input;
        transform.SetInput(0, input, true);
    }

    public void ClearInput()
    {
        input = null;
        use3D = false;
        transform.SetInput(0, null, true);
    }

    public DrawDescription Update(EffectDescription description)
    {
        use3D = false;
        var draw = description.DrawDescription;
        if (input is null)
            return draw;

        var frame = description.ItemPosition.Frame;
        var length = description.ItemDuration.Frame;
        var fps = description.FPS;

        // obj.w / obj.h та центр зображення
        var bounds = devices.DeviceContext.GetImageLocalBounds(input);
        float height = bounds.Bottom - bounds.Top;
        if (height <= 0)
            return draw;

        var result = WindowAnimationMath.Evaluate(
            (int)item.Version,
            frame / (double)fps,
            length / (double)fps,
            item.OpenDurationMs.GetValue(frame, length, fps),
            item.CloseDurationMs.GetValue(frame, length, fps),
            height);
        if (result is not { } pose)
            return draw;

        use3D = pose.Oz != 0 || pose.Rx != 0 || pose.Ry != 0;
        if (use3D)
        {
            transform.TransformMatrix = WindowAnimationMath.Perspective(
                pose,
                (bounds.Left + bounds.Right) / 2,
                (bounds.Top + bounds.Bottom) / 2,
                height);
        }

        return draw with
        {
            Draw = new(draw.Draw.X, draw.Draw.Y + (float)pose.Oy, draw.Draw.Z),
            Zoom = draw.Zoom * (float)pose.Zoom,
            Opacity = draw.Opacity * pose.Alpha,
        };
    }

    public void Dispose()
    {
        transform.SetInput(0, null, true);
        transformed.Dispose();
        transform.Dispose();
    }
}
