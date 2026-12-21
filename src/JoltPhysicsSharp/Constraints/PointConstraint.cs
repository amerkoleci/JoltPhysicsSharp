// Copyright (c) Amer Koleci and Contributors.
// Licensed under the MIT License (MIT). See LICENSE in the repository root for more information.

using System.Numerics;
using System.Runtime.CompilerServices;
using static JoltPhysicsSharp.JoltApi;

namespace JoltPhysicsSharp;

public sealed unsafe class PointConstraintSettings : TwoBodyConstraintSettings
{
    public PointConstraintSettings()
    {
        if (DoublePrecision)
        {
            JPH_PointConstraintSettingsDouble nativeDouble;
            JPH_PointConstraintSettings_Init(&nativeDouble);

            FromNative(nativeDouble);
            return;
        }

        JPH_PointConstraintSettings native;
        JPH_PointConstraintSettings_Init(&native);

        FromNative(native);

    }

    internal PointConstraintSettings(in JPH_PointConstraintSettings native)
    {
        FromNative(native);
    }

    internal PointConstraintSettings(in JPH_PointConstraintSettingsDouble native)
    {
        FromNative(native);
    }

    public ConstraintSpace Space { get; set; }
    public Vector3 Point1
    {
        get => (Vector3)RPoint1;
        set => RPoint1 = value;
    }

    /// <summary>
    /// <see cref="Point1"/> in full precision (used as is when double precision is enabled, see <see cref="Foundation.Init(bool)"/>).
    /// </summary>
    public RVector3 RPoint1 { get; set; }
    public Vector3 Point2
    {
        get => (Vector3)RPoint2;
        set => RPoint2 = value;
    }

    /// <summary>
    /// <see cref="Point2"/> in full precision (used as is when double precision is enabled, see <see cref="Foundation.Init(bool)"/>).
    /// </summary>
    public RVector3 RPoint2 { get; set; }

    public override TwoBodyConstraint CreateConstraint(in Body body1, in Body body2)
    {
        return new PointConstraint(CreateConstraintNative(in body1, in body2));
    }

    internal nint CreateConstraintNative(in Body body1, in Body body2)
    {
        if (DoublePrecision)
        {
            JPH_PointConstraintSettingsDouble nativeSettingsDouble;
            ToNative(&nativeSettingsDouble);

            return JPH_PointConstraint_Create(&nativeSettingsDouble, body1.Handle, body2.Handle);
        }

        JPH_PointConstraintSettings nativeSettings;
        ToNative(&nativeSettings);

        return JPH_PointConstraint_Create(&nativeSettings, body1.Handle, body2.Handle);
    }

    private void FromNative(in JPH_PointConstraintSettings native)
    {
        FromNative(native.baseSettings);

        Space = native.space;
        Point1 = native.point1;
        Point2 = native.point2;
    }

    private void FromNative(in JPH_PointConstraintSettingsDouble native)
    {
        FromNative(native.baseSettings);

        Space = native.space;
        RPoint1 = native.point1;
        RPoint2 = native.point2;
    }

    internal void ToNative(JPH_PointConstraintSettings* native)
    {
        ToNative(ref native->baseSettings);

        native->space = Space;
        native->point1 = Point1;
        native->point2 = Point2;
    }

    internal void ToNative(JPH_PointConstraintSettingsDouble* native)
    {
        ToNative(ref native->baseSettings);

        native->space = Space;
        native->point1 = RPoint1;
        native->point2 = RPoint2;
    }
}

public sealed unsafe class PointConstraint : TwoBodyConstraint
{
    internal PointConstraint(nint handle)
        : base(handle)
    {
    }

    public PointConstraint(PointConstraintSettings settings, in Body body1, in Body body2)
        : base(settings.CreateConstraintNative(in body1, in body2))
    {
    }

    public PointConstraintSettings Settings
    {
        get
        {
            if (DoublePrecision)
            {
                JPH_PointConstraint_GetSettings(Handle, out JPH_PointConstraintSettingsDouble nativeDouble);
                return new(nativeDouble);
            }

            JPH_PointConstraint_GetSettings(Handle, out JPH_PointConstraintSettings native);
            return new(native);
        }
    }

    public void SetPoint1(ConstraintSpace space, in Vector3 value)
    {
        fixed (Vector3* valuePtr = &value)
            JPH_PointConstraint_SetPoint1(Handle, space, valuePtr);
    }

    public void SetPoint2(ConstraintSpace space, in Vector3 value)
    {
        fixed (Vector3* valuePtr = &value)
            JPH_PointConstraint_SetPoint2(Handle, space, valuePtr);
    }

    public Vector3 TotalLambdaPosition
    {
        get
        {
            JPH_PointConstraint_GetTotalLambdaPosition(Handle, out Vector3 result);
            return result;
        }
    }

    public void GetTotalLambdaPosition(out Vector3 result)
    {
        JPH_PointConstraint_GetTotalLambdaPosition(Handle, out result);
    }
}
