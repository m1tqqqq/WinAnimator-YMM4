using System.Numerics;

namespace WindowAnimator;

public readonly record struct WindowPose(
    double Oy, double Oz, double Rx, double Ry, double Zoom, double Alpha);

public static class WindowAnimationMath
{
    const double CameraDistance = 1024.0;
    const double DepthRatio = 0.8;

    /// <summary>null = стабільна середина кліпу, кадр не чіпаємо.</summary>
    public static WindowPose? Evaluate(
        int version, double time, double totalTime,
        double openMs, double closeMs, double height)
    {
        double openDuration = openMs / 1000.0;
        double closeDuration = closeMs / 1000.0;
        double openAlphaDuration = openDuration * (0.083 / 0.25);
        double closeAlphaDuration = closeDuration * (0.15 / 0.175);

        // Тривалість 0 = анімації немає (без ділення на нуль)
        double In(double d) => d > 0 ? Math.Clamp(time / d, 0, 1) : 1;
        double Out(double d) => d > 0 ? Math.Clamp(1 - (totalTime - time) / d, 0, 1) : 0;

        double progressOpen = In(openDuration);
        double progressClose = Out(closeDuration);
        if (progressOpen >= 1 && progressClose <= 0)
            return null;

        bool open = !(progressClose > 0);
        double p = open ? progressOpen : progressClose;

        double closeAlpha = Out(closeAlphaDuration);
        double openAlpha = closeAlpha > 0 ? 0 : In(openAlphaDuration);

        double oy = 0, oz = 0, rx = 0, ry = 0, zoom = 1, alpha = 1, e;

        switch (version)
        {
            case 0: // Windows Vista/7
            case 1: // Windows 8.x
                e = version == 0
                    ? (open ? Math.Sqrt(p) : 1 - Math.Sqrt(1 - p))
                    : (open ? CubicBezier(p, 0.1, 0.25, 0.75, 0.9) : CubicBezier(p, 0.25, 0.1, 0.9, 0.75));
                oz = open ? (1 - e) * 128 : e * 100;
                rx = open ? (1 - e) * 5 : e * -5;
                ry = open ? 0 : e * -2;
                oy = open ? (1 - e) * (height * -0.017) : 0;
                alpha = open ? e : version == 0 ? 1 - p : 1 - e;
                break;

            case 2: // Windows 10 Beta (v1)
                e = open ? CubicBezier(p, 0.1, 0.25, 0.75, 0.9) : CubicBezier(p, 0.25, 0.1, 0.9, 0.75);
                oy = open ? (1 - e) * (height * -0.017) : 0;
                alpha = open ? e : 1 - e;
                break;

            case 3: // Windows 10 Beta (v2)
                e = Math.Sqrt(p);
                zoom = open ? 1.02 - 0.02 * e : 1 - 0.05 * e;
                alpha = open ? e : 1 - Math.Sqrt(closeAlpha);
                break;

            case 4: // Windows 10
                e = CubicBezier(p, 0.1, 0.25, 0.75, 0.9);
                zoom = open ? 0.95 + 0.05 * e : 1 - 0.05 * e;
                alpha = open ? e : 1 - CubicBezier(closeAlpha, 0.1, 0.25, 0.75, 0.9);
                break;

            case 5: // Windows 11
                e = open ? CubicBezier(p, 0, 0, 0, 1) : CubicBezier(p, 1, 1, 0, 1);
                zoom = open ? 0.8 + 0.2 * e : 1 - 0.05 * e;
                alpha = open ? openAlpha : 1 - closeAlpha;
                break;

            case 6: // KDE Plasma
                e = open ? CubicBezier(p, 0.33, 1, 0.68, 1) : CubicBezier(p, 0.32, 0, 0.67, 0);
                zoom = open ? 0.8 + 0.2 * e : 1 - 0.2 * e;
                alpha = open ? e : 1 - e;
                break;
        }

        return new WindowPose(oy, oz, rx, ry, zoom, alpha);
    }

    public static double CubicBezier(double t, double x1, double y1, double x2, double y2)
    {
        if (t <= 0) return 0;
        if (t >= 1) return 1;

        double u = t;
        for (int i = 0; i < 8; i++)
        {
            double u2 = u * u, u3 = u * u * u;
            double x = 3 * (1 - u) * (1 - u) * u * x1 + 3 * (1 - u) * u2 * x2 + u3;
            double dx = 3 * (1 - u) * (1 - u) * x1 + 6 * (1 - u) * u * (x2 - x1) + 3 * u2 * (1 - x2);
            if (dx == 0) break;
            u = Math.Clamp(u - (x - t) / dx, 0, 1);
        }

        double v2 = u * u, v3 = u * u * u;
        return 3 * (1 - u) * (1 - u) * u * y1 + 3 * (1 - u) * v2 * y2 + v3;
    }

    /// <summary>
    /// Еквівалент tempbuffer + obj.draw у пікселях вихідного зображення.
    /// size = 1024 / (h * 0.8), тому після ділення на size камера = h * 0.8,
    /// а глибина = oz / size. Вісь Z спрямована від глядача.
    /// </summary>
    public static Matrix4x4 Perspective(in WindowPose pose, float centerX, float centerY, float height)
    {
        float distance = (float)(height * DepthRatio);
        float depth = (float)(pose.Oz * distance / CameraDistance);
        const float Rad = MathF.PI / 180f;

        var projection = Matrix4x4.Identity;
        projection.M34 = 1f / distance;

        var m = Matrix4x4.CreateTranslation(-centerX, -centerY, 0)
              * Matrix4x4.CreateRotationY((float)pose.Ry * Rad)
              * Matrix4x4.CreateRotationX((float)pose.Rx * Rad)
              * Matrix4x4.CreateTranslation(0, 0, depth)
              * projection
              * Matrix4x4.CreateTranslation(centerX, centerY, 0);

        // Результат лишаємо в площині Z=0 (перспектива вже у W)
        m.M13 = m.M23 = m.M43 = 0;
        m.M33 = 1;
        return m;
    }
}
