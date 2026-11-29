// Copyright (c) Amer Koleci and Contributors.
// Licensed under the MIT License (MIT). See LICENSE in the repository root for more information.

using System.Numerics;
using JoltPhysicsSharp;

namespace HelloWorld;

public abstract class Sample : IDisposable
{
    private const int MaxBodies = 65536;
    private const int MaxBodyPairs = 65536;
    private const int MaxContactConstraints = 65536;
    private const int NumBodyMutexes = 0;

    protected static class Layers
    {
        public static readonly ObjectLayer NonMoving = 0;
        public static readonly ObjectLayer Moving = 1;
    };

    protected static class BroadPhaseLayers
    {
        public static readonly BroadPhaseLayer NonMoving = 0;
        public static readonly BroadPhaseLayer Moving = 1;
    };

    protected const int NumLayers = 2;
    protected readonly List<Body> _bodies = [];

    protected Sample()
    {
        TempAllocator = TempAllocator.CreateDefault();
        JobSystem = new JobSystemThreadPool();
    }

    public TempAllocator TempAllocator { get; }
    public JobSystem JobSystem { get; set; }
    public PhysicsSystem? System { get; private set; }
    public BodyInterface BodyInterface => System!.BodyInterface;
    public BodyLockInterface BodyLockInterface => System!.BodyLockInterface;

    public virtual void Dispose()
    {
        foreach (Body body in _bodies)
        {
            BodyInterface.RemoveAndDestroyBody(body.ID);
        }
        _bodies.Clear();

        System?.Dispose();
        JobSystem.Dispose();
        TempAllocator.Dispose();
    }

    public virtual void Initialize()
    {
        using ObjectLayerPairFilter objectLayerPairFilter = CreateObjectLayerPairFilter();
        using BroadPhaseLayerInterface broadPhaseLayerInterface = CreateBroadPhaseLayerInterface();
        using ObjectVsBroadPhaseLayerFilter objectVsBroadPhaseLayerFilter = CreateObjectVsBroadPhaseLayerFilter(broadPhaseLayerInterface, objectLayerPairFilter);

        PhysicsSystemSettings settings = new()
        {
            MaxBodies = MaxBodies,
            MaxBodyPairs = MaxBodyPairs,
            MaxContactConstraints = MaxContactConstraints,
            NumBodyMutexes = NumBodyMutexes,
            ObjectLayerPairFilter = objectLayerPairFilter,
            BroadPhaseLayerInterface = broadPhaseLayerInterface,
            ObjectVsBroadPhaseLayerFilter = objectVsBroadPhaseLayerFilter
        };

        System = new(settings);

        // ContactListener
        System.OnContactValidate += OnContactValidate;
        System.OnContactAdded += OnContactAdded;
        System.OnContactPersisted += OnContactPersisted;
        System.OnContactRemoved += OnContactRemoved;
        // BodyActivationListener
        System.OnBodyActivated += OnBodyActivated;
        System.OnBodyDeactivated += OnBodyDeactivated;
    }

    public abstract void Run();

    protected virtual ObjectLayerPairFilter CreateObjectLayerPairFilter()
    {
        // We use only 2 layers: one for non-moving objects and one for moving objects
        ObjectLayerPairFilterTable objectLayerPairFilter = new(2);
        objectLayerPairFilter.EnableCollision(Layers.NonMoving, Layers.Moving);
        objectLayerPairFilter.EnableCollision(Layers.Moving, Layers.Moving);
        return objectLayerPairFilter;
    }

    protected virtual BroadPhaseLayerInterface CreateBroadPhaseLayerInterface()
    {
        // We use a 1-to-1 mapping between object layers and broadphase layers
        BroadPhaseLayerInterfaceTable broadPhaseLayerInterface = new(2, 2);
        broadPhaseLayerInterface.MapObjectToBroadPhaseLayer(Layers.NonMoving, BroadPhaseLayers.NonMoving);
        broadPhaseLayerInterface.MapObjectToBroadPhaseLayer(Layers.Moving, BroadPhaseLayers.Moving);
        return broadPhaseLayerInterface;
    }

    protected virtual ObjectVsBroadPhaseLayerFilter CreateObjectVsBroadPhaseLayerFilter(BroadPhaseLayerInterface broadPhaseLayerInterface, ObjectLayerPairFilter objectLayerPairFilter)
    {
        return new ObjectVsBroadPhaseLayerFilterTable(broadPhaseLayerInterface, 2, objectLayerPairFilter, 2);
    }

    protected Body CreateFloor(float size, ObjectLayer layer)
    {
        BoxShape shape = new(new Vector3(size, 1.0f, size));
        using BodyCreationSettings creationSettings = new(shape, new Vector3(0, -1.0f, 0.0f), Quaternion.Identity, MotionType.Static, layer);
        Body body = BodyInterface.CreateBody(creationSettings);
        BodyInterface.AddBody(body.ID, Activation.DontActivate);
        _bodies.Add(body);
        return body;
    }

    protected Body CreateBox(in Vector3 halfExtent,
        in Vector3 position,
        in Quaternion rotation,
        MotionType motionType,
        ObjectLayer layer,
        Activation activation = Activation.Activate)
    {
        BoxShape shape = new(halfExtent);
        using BodyCreationSettings creationSettings = new(shape, position, rotation, motionType, layer);
        Body body = BodyInterface.CreateBody(creationSettings);
        BodyInterface.AddBody(body.ID, activation);
        _bodies.Add(body);
        return body;
    }

    protected Body CreateSphere(float radius,
        in Vector3 position,
        in Quaternion rotation,
        MotionType motionType,
        ObjectLayer layer,
        Activation activation = Activation.Activate)
    {
        SphereShape shape = new(radius);
        using BodyCreationSettings creationSettings = new(shape, position, rotation, motionType, layer);
        Body body = BodyInterface.CreateBody(creationSettings);
        BodyInterface.AddBody(body.ID, activation);
        _bodies.Add(body);
        return body;
    }

    protected virtual ValidateResult OnContactValidate(PhysicsSystem system, in Body body1, in Body body2, RVector3 baseOffset, in CollideShapeResult collisionResult)
    {
        Console.WriteLine("Contact validate callback");

        // Allows you to ignore a contact before it is created (using layers to not make objects collide is cheaper!)
        return ValidateResult.AcceptAllContactsForThisBodyPair;
    }

    protected virtual void OnContactAdded(PhysicsSystem system, in Body body1, in Body body2, in ContactManifold manifold, ref ContactSettings settings)
    {
        Console.WriteLine("A contact was added");
    }

    protected virtual void OnContactPersisted(PhysicsSystem system, in Body body1, in Body body2, in ContactManifold manifold, ref ContactSettings settings)
    {
        Console.WriteLine("A contact was persisted");
    }

    protected virtual void OnContactRemoved(PhysicsSystem system, ref SubShapeIDPair subShapePair)
    {
        Console.WriteLine("A contact was removed");
    }

    protected virtual void OnBodyActivated(PhysicsSystem system, in BodyID bodyID, ulong bodyUserData)
    {
        Console.WriteLine("A body got activated");
    }

    protected virtual void OnBodyDeactivated(PhysicsSystem system, in BodyID bodyID, ulong bodyUserData)
    {
        Console.WriteLine("A body went to sleep");
    }
}
