// Copyright (c) Amer Koleci and Contributors.
// Licensed under the MIT License (MIT). See LICENSE in the repository root for more information.

using System.Numerics;
using System.Runtime.CompilerServices;
using NUnit.Framework;

namespace JoltPhysicsSharp.Tests;

[TestFixture(TestOf = typeof(Constraint))]
public class ConstraintsTests : BaseTest
{
    private static readonly ObjectLayer s_layer = 0;
    private static readonly BroadPhaseLayer s_broadPhaseLayer = 0;
    private static readonly RVector3 s_point1 = new(0.25, -1.5, 2.125);
    private static readonly RVector3 s_point2 = new(-0.75, 0.5, -3.0625);

    [Test]
    public static void TestHingeConstraintSettings()
    {
        HingeConstraintSettings settings = new();
    }

    // The sizes of joltc's settings structs (joltc.h): JPH_RVec3 is three floats in joltc and three doubles in joltc_double.
    [TestCase("JPH_FixedConstraintSettings", 112, 136)]
    [TestCase("JPH_DistanceConstraintSettings", 80, 112)]
    [TestCase("JPH_PointConstraintSettings", 64, 88)]
    [TestCase("JPH_HingeConstraintSettings", 160, 192)]
    [TestCase("JPH_SliderConstraintSettings", 168, 192)]
    [TestCase("JPH_ConeConstraintSettings", 88, 120)]
    [TestCase("JPH_SwingTwistConstraintSettings", 192, 216)]
    [TestCase("JPH_SixDOFConstraintSettings", 392, 416)]
    public static void TestConstraintSettingsLayouts(string name, int singlePrecisionSize, int doublePrecisionSize)
    {
        Assert.That(SizeOfNative(name), Is.EqualTo(singlePrecisionSize));
        Assert.That(SizeOfNative(name + "Double"), Is.EqualTo(doublePrecisionSize));
    }

    // joltc's defaults, read through the layout of the precision in use: a layout that does not match misreads every field after the first point.
    [Test]
    public static void TestConstraintSettingsDefaults()
    {
        FixedConstraintSettings fixedSettings = new();
        Assert.That(fixedSettings.Space, Is.EqualTo(ConstraintSpace.WorldSpace));
        Assert.That(fixedSettings.RPoint1, Is.EqualTo(new RVector3(0, 0, 0)));
        Assert.That(fixedSettings.AxisX1, Is.EqualTo(Vector3.UnitX));
        Assert.That(fixedSettings.AxisY1, Is.EqualTo(Vector3.UnitY));
        Assert.That(fixedSettings.RPoint2, Is.EqualTo(new RVector3(0, 0, 0)));
        Assert.That(fixedSettings.AxisX2, Is.EqualTo(Vector3.UnitX));
        Assert.That(fixedSettings.AxisY2, Is.EqualTo(Vector3.UnitY));

        HingeConstraintSettings hingeSettings = new();
        Assert.That(hingeSettings.HingeAxis1, Is.EqualTo(Vector3.UnitY));
        Assert.That(hingeSettings.NormalAxis1, Is.EqualTo(Vector3.UnitX));
        Assert.That(hingeSettings.HingeAxis2, Is.EqualTo(Vector3.UnitY));
        Assert.That(hingeSettings.NormalAxis2, Is.EqualTo(Vector3.UnitX));
        Assert.That(hingeSettings.LimitsMin, Is.EqualTo(-MathF.PI));
        Assert.That(hingeSettings.LimitsMax, Is.EqualTo(MathF.PI));
        Assert.That(hingeSettings.MaxFrictionTorque, Is.EqualTo(0.0f));

        DistanceConstraintSettings distanceSettings = new();
        Assert.That(distanceSettings.MinDistance, Is.EqualTo(-1.0f));
        Assert.That(distanceSettings.MaxDistance, Is.EqualTo(-1.0f));

        SliderConstraintSettings sliderSettings = new();
        Assert.That(sliderSettings.SliderAxis2, Is.EqualTo(Vector3.UnitX));
        Assert.That(sliderSettings.NormalAxis2, Is.EqualTo(Vector3.UnitY));
        Assert.That(sliderSettings.LimitsMin, Is.EqualTo(float.MinValue));
        Assert.That(sliderSettings.LimitsMax, Is.EqualTo(float.MaxValue));

        ConeConstraintSettings coneSettings = new();
        Assert.That(coneSettings.TwistAxis2, Is.EqualTo(Vector3.UnitX));
        Assert.That(coneSettings.HalfConeAngle, Is.EqualTo(0.0f));

        SwingTwistConstraintSettings swingTwistSettings = new();
        Assert.That(swingTwistSettings.TwistAxis2, Is.EqualTo(Vector3.UnitX));
        Assert.That(swingTwistSettings.PlaneAxis2, Is.EqualTo(Vector3.UnitY));

        SixDOFConstraintSettings sixDOFSettings = new();
        Assert.That(sixDOFSettings.AxisX2, Is.EqualTo(Vector3.UnitX));
        Assert.That(sixDOFSettings.AxisY2, Is.EqualTo(Vector3.UnitY));
        Assert.That(sixDOFSettings.IsFreeAxis(SixDOFConstraintAxis.RotationZ), Is.True);
    }

    [Test]
    public static void TestFixedConstraintKeepsItsPoints()
    {
        using World world = new();
        FixedConstraintSettings settings = new()
        {
            Space = ConstraintSpace.LocalToBodyCOM,
            AutoDetectPoint = false,
            RPoint1 = s_point1,
            RPoint2 = s_point2,
        };

        using FixedConstraint constraint = (FixedConstraint)settings.CreateConstraint(world.Body1, world.Body2);

        FixedConstraintSettings read = constraint.Settings;
        Assert.That(read.Space, Is.EqualTo(ConstraintSpace.LocalToBodyCOM));
        Assert.That(read.RPoint1, Is.EqualTo(s_point1));
        Assert.That(read.RPoint2, Is.EqualTo(s_point2));
        Assert.That(read.Point1, Is.EqualTo((Vector3)s_point1));
    }

    [Test]
    public static void TestHingeConstraintKeepsItsPoints()
    {
        using World world = new();
        HingeConstraintSettings settings = new()
        {
            Space = ConstraintSpace.LocalToBodyCOM,
            RPoint1 = s_point1,
            HingeAxis1 = Vector3.UnitZ,
            NormalAxis1 = Vector3.UnitX,
            RPoint2 = s_point2,
            HingeAxis2 = Vector3.UnitZ,
            NormalAxis2 = Vector3.UnitX,
            LimitsMin = -0.5f,
            LimitsMax = 0.75f,
        };

        using HingeConstraint constraint = (HingeConstraint)settings.CreateConstraint(world.Body1, world.Body2);

        Assert.That(constraint.LocalSpacePoint1, Is.EqualTo((Vector3)s_point1));
        Assert.That(constraint.LocalSpacePoint2, Is.EqualTo((Vector3)s_point2));
        Assert.That(constraint.LocalSpaceHingeAxis1, Is.EqualTo(Vector3.UnitZ));
        Assert.That(constraint.LocalSpaceNormalAxis2, Is.EqualTo(Vector3.UnitX));
        Assert.That(constraint.LimitsMin, Is.EqualTo(-0.5f));
        Assert.That(constraint.LimitsMax, Is.EqualTo(0.75f));

        HingeConstraintSettings read = constraint.Settings;
        Assert.That(read.RPoint1, Is.EqualTo(s_point1));
        Assert.That(read.RPoint2, Is.EqualTo(s_point2));
        Assert.That(read.HingeAxis1, Is.EqualTo(Vector3.UnitZ));
        Assert.That(read.NormalAxis1, Is.EqualTo(Vector3.UnitX));
        Assert.That(read.LimitsMin, Is.EqualTo(-0.5f));
        Assert.That(read.LimitsMax, Is.EqualTo(0.75f));
    }

    [Test]
    public static void TestOtherConstraintsKeepTheirPoints()
    {
        using World world = new();

        using (PointConstraint c = new(new PointConstraintSettings { Space = ConstraintSpace.LocalToBodyCOM, RPoint1 = s_point1, RPoint2 = s_point2 }, world.Body1, world.Body2))
        {
            Assert.That(c.Settings.RPoint1, Is.EqualTo(s_point1));
            Assert.That(c.Settings.RPoint2, Is.EqualTo(s_point2));
        }

        using (DistanceConstraint c = new(new DistanceConstraintSettings { Space = ConstraintSpace.LocalToBodyCOM, RPoint1 = s_point1, RPoint2 = s_point2, MinDistance = 1, MaxDistance = 2 }, world.Body1, world.Body2))
        {
            Assert.That(c.Settings.RPoint1, Is.EqualTo(s_point1));
            Assert.That(c.Settings.RPoint2, Is.EqualTo(s_point2));
            Assert.That(c.Settings.MinDistance, Is.EqualTo(1.0f));
            Assert.That(c.Settings.MaxDistance, Is.EqualTo(2.0f));
        }

        using (SliderConstraint c = new(new SliderConstraintSettings { Space = ConstraintSpace.LocalToBodyCOM, RPoint1 = s_point1, RPoint2 = s_point2, LimitsMin = -1, LimitsMax = 1 }, world.Body1, world.Body2))
        {
            Assert.That(c.Settings.RPoint1, Is.EqualTo(s_point1));
            Assert.That(c.Settings.RPoint2, Is.EqualTo(s_point2));
            Assert.That(c.Settings.LimitsMax, Is.EqualTo(1.0f));
        }

        using (ConeConstraint c = new(new ConeConstraintSettings { Space = ConstraintSpace.LocalToBodyCOM, RPoint1 = s_point1, RPoint2 = s_point2, HalfConeAngle = 0.5f }, world.Body1, world.Body2))
        {
            Assert.That(c.Settings.RPoint1, Is.EqualTo(s_point1));
            Assert.That(c.Settings.RPoint2, Is.EqualTo(s_point2));
            Assert.That(c.Settings.HalfConeAngle, Is.EqualTo(0.5f).Within(1.0e-6f));
        }

        using (SwingTwistConstraint c = new(new SwingTwistConstraintSettings { Space = ConstraintSpace.LocalToBodyCOM, RPosition1 = s_point1, RPosition2 = s_point2 }, world.Body1, world.Body2))
        {
            Assert.That(c.Settings.RPosition1, Is.EqualTo(s_point1));
            Assert.That(c.Settings.RPosition2, Is.EqualTo(s_point2));
        }

        using (SixDOFConstraint c = new(new SixDOFConstraintSettings { Space = ConstraintSpace.LocalToBodyCOM, RPosition1 = s_point1, RPosition2 = s_point2 }, world.Body1, world.Body2))
        {
            Assert.That(c.Settings.RPosition1, Is.EqualTo(s_point1));
            Assert.That(c.Settings.RPosition2, Is.EqualTo(s_point2));
        }
    }

    // Far from the origin, world space points need double precision: a float cannot hold 100000001.5.
    [Test]
    public static void TestWorldSpacePointsFarFromTheOrigin()
    {
        if (!DoublePrecision)
        {
            Assert.Ignore("Needs double precision (build the tests with -p:JoltDoublePrecision=true).");
        }

        using World world = new(new RVector3(1.0e8, 0, 0), new RVector3(1.0e8 + 3, 0, 0));
        RVector3 joint = new(1.0e8 + 1.5, 0.5, 0);
        HingeConstraintSettings settings = new()
        {
            Space = ConstraintSpace.WorldSpace,
            RPoint1 = joint,
            RPoint2 = joint,
            HingeAxis1 = Vector3.UnitZ,
            NormalAxis1 = Vector3.UnitX,
            HingeAxis2 = Vector3.UnitZ,
            NormalAxis2 = Vector3.UnitX,
        };

        using HingeConstraint constraint = (HingeConstraint)settings.CreateConstraint(world.Body1, world.Body2);

        Assert.That(constraint.LocalSpacePoint1, Is.EqualTo(new Vector3(1.5f, 0.5f, 0)));
        Assert.That(constraint.LocalSpacePoint2, Is.EqualTo(new Vector3(-1.5f, 0.5f, 0)));
    }

    // The precision is fixed once the native library is loaded (the fixture has already called into it).
    [Test]
    public static void TestPrecisionCannotChangeOnceLoaded()
    {
        Assert.That(() => Foundation.Init(!DoublePrecision), Throws.InvalidOperationException);
    }

    private static int SizeOfNative(string name)
    {
        Type type = typeof(Foundation).Assembly.GetType($"JoltPhysicsSharp.JoltApi+{name}", throwOnError: true)!;
        return (int)typeof(Unsafe).GetMethod(nameof(Unsafe.SizeOf))!.MakeGenericMethod(type).Invoke(null, null)!;
    }

    // Two dynamic boxes in a physics system, in the precision in use.
    private sealed class World : IDisposable
    {
        private readonly PhysicsSystem _system;

        public World()
            : this(new RVector3(0, 0, 0), new RVector3(2, 0, 0))
        {
        }

        public World(in RVector3 position1, in RVector3 position2)
        {
            ObjectLayerPairFilterTable objectLayerPairFilter = new(1);
            objectLayerPairFilter.EnableCollision(s_layer, s_layer);
            BroadPhaseLayerInterfaceTable broadPhaseLayerInterface = new(1, 1);
            broadPhaseLayerInterface.MapObjectToBroadPhaseLayer(s_layer, s_broadPhaseLayer);
            ObjectVsBroadPhaseLayerFilterTable objectVsBroadPhaseLayerFilter = new(broadPhaseLayerInterface, 1, objectLayerPairFilter, 1);

            _system = new PhysicsSystem(new PhysicsSystemSettings
            {
                ObjectLayerPairFilter = objectLayerPairFilter,
                BroadPhaseLayerInterface = broadPhaseLayerInterface,
                ObjectVsBroadPhaseLayerFilter = objectVsBroadPhaseLayerFilter,
            });

            Body1 = AddBox(position1);
            Body2 = AddBox(position2);
        }

        public Body Body1 { get; }
        public Body Body2 { get; }

        private Body AddBox(in RVector3 position)
        {
            BoxShape shape = new(new Vector3(0.5f));
            using BodyCreationSettings settings = DoublePrecision
                ? new BodyCreationSettings(shape, position, Quaternion.Identity, MotionType.Dynamic, s_layer)
                : new BodyCreationSettings(shape, (Vector3)position, Quaternion.Identity, MotionType.Dynamic, s_layer);
            Body body = _system.BodyInterface.CreateBody(settings);
            _system.BodyInterface.AddBody(body.ID, Activation.DontActivate);
            return body;
        }

        public void Dispose()
        {
            _system.BodyInterface.RemoveAndDestroyBody(Body1.ID);
            _system.BodyInterface.RemoveAndDestroyBody(Body2.ID);
            _system.Dispose();
        }
    }
}
