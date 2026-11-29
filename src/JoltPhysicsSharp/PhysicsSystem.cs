// Copyright (c) Amer Koleci and Contributors.
// Licensed under the MIT License (MIT). See LICENSE in the repository root for more information.

using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using static JoltPhysicsSharp.JoltApi;

namespace JoltPhysicsSharp;

public delegate ValidateResult ContactValidateHandler(PhysicsSystem system, in Body body1, in Body body2, RVector3 baseOffset, in CollideShapeResult collisionResult);
public delegate void ContactAddedHandler(PhysicsSystem system, in Body body1, in Body body2, in ContactManifold manifold, ref ContactSettings settings);
public delegate void ContactPersistedHandler(PhysicsSystem system, in Body body1, in Body body2, in ContactManifold manifold, ref ContactSettings settings);
public delegate void ContactRemovedHandler(PhysicsSystem system, ref SubShapeIDPair subShapePair);
public delegate void BodyActivationHandler(PhysicsSystem system, in BodyID bodyID, ulong bodyUserData);

/// <summary>
/// Settings for creating a <see cref="PhysicsSystem"/>.
/// </summary>
/// <remarks>
/// Configure filters before creating the object-versus-broad-phase filter. The Table filter copies
/// the configuration at creation; the Mask filter retains a reference to the broad-phase interface.
/// Successful native creation transfers all three filters to the system, even if later setup fails.
/// Transferred filters cannot be shared or reconfigured; disposing them has no effect.
/// System teardown invalidates their wrappers. Externally synchronize construction, configuration, and disposal.
/// </remarks>
public struct PhysicsSystemSettings
{
    public int MaxBodies { get; set; } = 10240;
    public int NumBodyMutexes { get; set; } = 0;
    public int MaxBodyPairs { get; set; } = 65536;
    public int MaxContactConstraints { get; set; } = 10240;
    public required ObjectLayerPairFilter ObjectLayerPairFilter { get; set; }
    public required BroadPhaseLayerInterface BroadPhaseLayerInterface { get; set; }
    public required ObjectVsBroadPhaseLayerFilter ObjectVsBroadPhaseLayerFilter { get; set; }

    public PhysicsSystemSettings()
    {
    }
}

public sealed unsafe class PhysicsSystem : NativeObject
{
    private static readonly JPH_ContactListener_Procs _contactListener_Procs;
    private static readonly JPH_ContactListener_ProcsDouble _contactListener_ProcsDouble;
    private static readonly JPH_BodyActivationListener_Procs _bodyActivationListener_Procs;

    private readonly nint _listenerUserData;
    private readonly nint _contactListenerHandle;
    private readonly nint _bodyActivationListenerHandle;

    private readonly ObjectLayerPairFilter? _objectLayerPairFilter;
    private readonly BroadPhaseLayerInterface? _broadPhaseLayerInterface;
    private readonly ObjectVsBroadPhaseLayerFilter? _objectVsBroadPhaseLayerFilter;

    static PhysicsSystem()
    {
        if (!DoublePrecision)
        {
            _contactListener_Procs = new JPH_ContactListener_Procs
            {
                OnContactValidate = &OnContactValidateCallback,
                OnContactAdded = &OnContactAddedCallback,
                OnContactPersisted = &OnContactPersistedCallback,
                OnContactRemoved = &OnContactRemovedCallback
            };
            JPH_ContactListener_SetProcs(in _contactListener_Procs);
        }
        else
        {
            _contactListener_ProcsDouble = new JPH_ContactListener_ProcsDouble
            {
                OnContactValidate = &OnContactValidateCallbackDouble,
                OnContactAdded = &OnContactAddedCallback,
                OnContactPersisted = &OnContactPersistedCallback,
                OnContactRemoved = &OnContactRemovedCallback
            };
            JPH_ContactListener_SetProcs(in _contactListener_ProcsDouble);
        }

        _bodyActivationListener_Procs = new JPH_BodyActivationListener_Procs
        {
            OnBodyActivated = &OnBodyActivatedCallback,
            OnBodyDeactivated = &OnBodyDeactivatedCallback
        };
        JPH_BodyActivationListener_SetProcs(in _bodyActivationListener_Procs);
    }

    public PhysicsSystem(PhysicsSystemSettings settings)
        : base(0, true)
    {
        ArgumentNullException.ThrowIfNull(settings.ObjectLayerPairFilter, nameof(settings.ObjectLayerPairFilter));
        ObjectDisposedException.ThrowIf(settings.ObjectLayerPairFilter.IsDisposed, nameof(settings.ObjectLayerPairFilter));
        ArgumentNullException.ThrowIfNull(settings.BroadPhaseLayerInterface, nameof(settings.BroadPhaseLayerInterface));
        ObjectDisposedException.ThrowIf(settings.BroadPhaseLayerInterface.IsDisposed, nameof(settings.BroadPhaseLayerInterface));
        ArgumentNullException.ThrowIfNull(settings.ObjectVsBroadPhaseLayerFilter, nameof(settings.ObjectVsBroadPhaseLayerFilter));
        ObjectDisposedException.ThrowIf(settings.ObjectVsBroadPhaseLayerFilter.IsDisposed, nameof(settings.ObjectVsBroadPhaseLayerFilter));

        _objectLayerPairFilter = settings.ObjectLayerPairFilter;
        _broadPhaseLayerInterface = settings.BroadPhaseLayerInterface;
        _objectVsBroadPhaseLayerFilter = settings.ObjectVsBroadPhaseLayerFilter;
        _objectLayerPairFilter.AddReference();
        _broadPhaseLayerInterface.AddReference();
        _objectVsBroadPhaseLayerFilter.AddReference();

        NativePhysicsSystemSettings nativeSettings = new()
        {
            maxBodies = settings.MaxBodies,
            numBodyMutexes = settings.NumBodyMutexes,
            maxBodyPairs = settings.MaxBodyPairs,
            maxContactConstraints = settings.MaxContactConstraints,
            broadPhaseLayerInterface = _broadPhaseLayerInterface.Handle,
            objectLayerPairFilter = _objectLayerPairFilter.Handle,
            objectVsBroadPhaseLayerFilter = _objectVsBroadPhaseLayerFilter.Handle
        };

        // Allocate listeners first so failures do not consume the caller's filters.
        _listenerUserData = DelegateProxies.CreateUserData(this, true);
        _contactListenerHandle = JPH_ContactListener_Create(_listenerUserData);
        if (_contactListenerHandle == 0)
            throw new InvalidOperationException("Failed to create the contact listener.");

        _bodyActivationListenerHandle = JPH_BodyActivationListener_Create(_listenerUserData);
        if (_bodyActivationListenerHandle == 0)
            throw new InvalidOperationException("Failed to create the body activation listener.");

        nint handle = JPH_PhysicsSystem_Create(&nativeSettings);
        if (handle == 0)
            throw new InvalidOperationException("Failed to create the physics system.");

        Handle = handle;
        JPH_PhysicsSystem_SetContactListener(Handle, _contactListenerHandle);
        JPH_PhysicsSystem_SetBodyActivationListener(Handle, _bodyActivationListenerHandle);
    }

    internal PhysicsSystem(nint handle, bool ownsHandle)
        : base(handle, ownsHandle)
    {
    }

    protected override void DisposeNative()
    {
        DelegateProxies.GetUserData<PhysicsSystem>(_listenerUserData, out GCHandle gch);

        JPH_ContactListener_Destroy(_contactListenerHandle);
        JPH_BodyActivationListener_Destroy(_bodyActivationListenerHandle);
        JPH_PhysicsSystem_Destroy(Handle);
        gch.Free();
    }

    protected override void DisposeManaged()
    {
        _ = _objectLayerPairFilter?.Release();
        _ = _broadPhaseLayerInterface?.Release();
        _ = _objectVsBroadPhaseLayerFilter?.Release();
    }

    public PhysicsSettings Settings
    {
        get
        {
            PhysicsSettings result;
            JPH_PhysicsSystem_GetPhysicsSettings(Handle, &result);
            return result;
        }
        set
        {
            JPH_PhysicsSystem_SetPhysicsSettings(Handle, &value);
        }
    }

    public uint BodiesCount => JPH_PhysicsSystem_GetNumBodies(Handle);
    public uint GetNumActiveBodies(BodyType type) => JPH_PhysicsSystem_GetNumActiveBodies(Handle, type);
    public uint MaxBodies => JPH_PhysicsSystem_GetMaxBodies(Handle);
    public uint NumConstraints => JPH_PhysicsSystem_GetNumConstraints(Handle);

    #region Events
    /// <summary>
    /// Called after detecting a collision between a body pair, but before calling OnContactAdded and before adding the contact constraint.
    /// If the function returns false, the contact will not be added and any other contacts between this body pair will not be processed.
	/// This function will only be called once per PhysicsSystem::Update per body pair and may not be called again the next update
	/// if a contact persists and no new contact pairs between sub shapes are found.
	/// This is a rather expensive time to reject a contact point since a lot of the collision detection has happened already, make sure you
	/// filter out the majority of undesired body pairs through the ObjectLayerPairFilter that is registered on the PhysicsSystem.
	/// Note that this callback is called when all bodies are locked, so don't use any locking functions!
	/// The order of body 1 and 2 is undefined, but when one of the two bodies is dynamic it will be body 1
    /// </summary>
    public event ContactValidateHandler? OnContactValidate;

    /// <summary>
    /// Called whenever a new contact point is detected.
	/// Note that this callback is called when all bodies are locked, so don't use any locking functions!
	/// Body 1 and 2 will be sorted such that body 1 ID less than body 2 ID, so body 1 may not be dynamic.
	/// Note that only active bodies will report contacts, as soon as a body goes to sleep the contacts between that body and all other
	/// bodies will receive an OnContactRemoved callback, if this is the case then <see cref="Body.IsActive"/> will return false during the callback.
	/// When contacts are added, the constraint solver has not run yet, so the collision impulse is unknown at that point.
	/// The velocities of inBody1 and inBody2 are the velocities before the contact has been resolved, so you can use this to
	/// estimate the collision impulse to e.g. determine the volume of the impact sound to play.
    /// </summary>
    public event ContactAddedHandler? OnContactAdded;

    /// <summary>
    /// Called whenever a contact is detected that was also detected last update.
	/// Note that this callback is called when all bodies are locked, so don't use any locking functions!
	/// Body 1 and 2 will be sorted such that body 1 ID less than body 2 ID, so body 1 may not be dynamic.
    /// </summary>
    public event ContactPersistedHandler? OnContactPersisted;

    /// <summary>
    /// Called whenever a contact was detected last update but is not detected anymore.
    /// Note that this callback is called when all bodies are locked, so don't use any locking functions!
    /// Note that we're using BodyID's since the bodies may have been removed at the time of callback.
    /// Body 1 and 2 will be sorted such that body 1 ID less than body 2 ID, so body 1 may not be dynamic.
    /// </summary>
    public event ContactRemovedHandler? OnContactRemoved;

    /// <summary>
    /// Called whenever a body activates, note this can be called from any thread so make sure your code is thread safe.
	/// At the time of the callback the body inBodyID will be locked and no bodies can be activated/deactivated from the callback.
    /// </summary>
    public event BodyActivationHandler? OnBodyActivated;

    /// <summary>
    /// Called whenever a body deactivates, note this can be called from any thread so make sure your code is thread safe.
	/// At the time of the callback the body inBodyID will be locked and no bodies can be activated/deactivated from the callback.
    /// </summary>
    public event BodyActivationHandler? OnBodyDeactivated;
    #endregion Events

    public void SetSimShapeFilter(SimShapeFilter? filter)
    {
        ThrowIfDisposed();
        JPH_PhysicsSystem_SetSimShapeFilter(Handle, filter != null ? filter.Handle : 0);
    }

    public BodyInterface BodyInterface => new(JPH_PhysicsSystem_GetBodyInterface(GetHandleChecked()));
    public BodyInterface BodyInterfaceNoLock => new(JPH_PhysicsSystem_GetBodyInterfaceNoLock(GetHandleChecked()));

    public BodyLockInterface BodyLockInterface => new(JPH_PhysicsSystem_GetBodyLockInterface(GetHandleChecked()));
    public BodyLockInterface BodyLockInterfaceNoLock => new(JPH_PhysicsSystem_GetBodyLockInterfaceNoLock(GetHandleChecked()));

    public BroadPhaseQuery BroadPhaseQuery => new(JPH_PhysicsSystem_GetBroadPhaseQuery(GetHandleChecked()));

    public NarrowPhaseQuery NarrowPhaseQuery => new(JPH_PhysicsSystem_GetNarrowPhaseQuery(GetHandleChecked()));
    public NarrowPhaseQuery NarrowPhaseQueryNoLock => new(JPH_PhysicsSystem_GetNarrowPhaseQueryNoLock(GetHandleChecked()));

    public void OptimizeBroadPhase()
    {
        JPH_PhysicsSystem_OptimizeBroadPhase(GetHandleChecked());
    }

    public PhysicsUpdateError Update(float deltaTime, int collisionSteps, TempAllocator tempAllocator, JobSystem jobSystem)
    {
        return JPH_PhysicsSystem_Update(GetHandleChecked(), deltaTime, collisionSteps, tempAllocator.Handle, jobSystem.Handle);
    }

    public void ActivateBodiesInAABox(in BoundingBox box, ObjectLayer layer)
    {
        JPH_PhysicsSystem_ActivateBodiesInAABox(GetHandleChecked(), in box, layer.Value);
    }

    public bool WereBodiesInContact(in BodyID inBody1ID, in BodyID inBody2ID)
        => JPH_PhysicsSystem_WereBodiesInContact(GetHandleChecked(), inBody1ID, inBody2ID);

    public Vector3 Gravity
    {
        get
        {
            JPH_PhysicsSystem_GetGravity(GetHandleChecked(), out Vector3 value);
            return value;
        }
        set => JPH_PhysicsSystem_SetGravity(GetHandleChecked(), value);
    }

    public void GetGravity(out Vector3 gravity)
    {
        JPH_PhysicsSystem_GetGravity(GetHandleChecked(), out gravity);
    }

    public void AddConstraint(Constraint constraint)
    {
        JPH_PhysicsSystem_AddConstraint(GetHandleChecked(), constraint.Handle);
    }

    public void RemoveConstraint(Constraint constraint)
    {
        JPH_PhysicsSystem_RemoveConstraint(GetHandleChecked(), constraint.Handle);
    }

    public void AddConstraints(params Span<Constraint> constraints)
    {
        int count = constraints.Length;
        nint* constraintsPtr = stackalloc nint[count];
        for (int i = 0; i < count; i++)
        {
            constraintsPtr[i] = constraints[i].Handle;
        }
        JPH_PhysicsSystem_AddConstraints(GetHandleChecked(), constraintsPtr, (uint)count);
    }

    public void RemoveConstraints(params Span<Constraint> constraints)
    {
        int count = constraints.Length;
        nint* constraintsPtr = stackalloc nint[count];
        for (int i = 0; i < count; i++)
        {
            constraintsPtr[i] = constraints[i].Handle;
        }
        JPH_PhysicsSystem_RemoveConstraints(GetHandleChecked(), constraintsPtr, (uint)count);
    }

    public void AddStepListener(IPhysicsStepListener listener)
    {
        JPH_PhysicsSystem_AddStepListener(GetHandleChecked(), listener.Handle);
    }

    public void RemoveStepListener(IPhysicsStepListener listener)
    {
        JPH_PhysicsSystem_RemoveStepListener(GetHandleChecked(), listener.Handle);
    }

    public void GetBodies(BodyID* ids, uint count)
    {
        JPH_PhysicsSystem_GetBodies(GetHandleChecked(), ids, count);
    }

    public void GetActiveBodies(BodyType type, BodyID* ids, uint count)
    {
        JPH_PhysicsSystem_GetActiveBodies(GetHandleChecked(), type, ids, count);
    }

    public BodyID* GetActiveBodiesUnsafe(BodyType type)
    {
        return JPH_PhysicsSystem_GetActiveBodiesUnsafe(GetHandleChecked(), type);
    }

    public void DrawBodies(in DrawSettings settings, DebugRenderer renderer, BodyDrawFilter? bodyDrawFilter = default)
    {
        fixed (DrawSettings* settingsPtr = &settings)
        {
            JPH_PhysicsSystem_DrawBodies(GetHandleChecked(), settingsPtr, renderer.Handle, bodyDrawFilter != null ? bodyDrawFilter.Handle : 0);
        }
    }

    public void DrawConstraints(DebugRenderer renderer)
    {
        JPH_PhysicsSystem_DrawConstraints(GetHandleChecked(), renderer.Handle);
    }

    public void DrawConstraintLimits(DebugRenderer renderer)
    {
        JPH_PhysicsSystem_DrawConstraintLimits(GetHandleChecked(), renderer.Handle);
    }

    public void DrawConstraintReferenceFrame(DebugRenderer renderer)
    {
        JPH_PhysicsSystem_DrawConstraintReferenceFrame(GetHandleChecked(), renderer.Handle);
    }

    internal static PhysicsSystem? GetObject(nint handle) => GetOrAddObject(handle, h => new PhysicsSystem(h, false));

    #region ContactListener
    [UnmanagedCallersOnly]
    private static uint OnContactValidateCallback(nint context, nint body1, nint body2, Vector3* baseOffset, CollideShapeResult* collisionResult)
    {
        PhysicsSystem listener = DelegateProxies.GetUserData<PhysicsSystem>(context, out _);

        if (listener.OnContactValidate != null)
        {
            return (uint)listener.OnContactValidate(listener, Body.GetObject(body1)!, Body.GetObject(body2)!, new RVector3(*baseOffset), *collisionResult);
        }

        return (uint)ValidateResult.AcceptAllContactsForThisBodyPair;
    }

    [UnmanagedCallersOnly]
    private static uint OnContactValidateCallbackDouble(nint context, nint body1, nint body2, RVector3* baseOffset, CollideShapeResult* collisionResult)
    {
        PhysicsSystem listener = DelegateProxies.GetUserData<PhysicsSystem>(context, out _);

        if (listener.OnContactValidate != null)
        {
            return (uint)listener.OnContactValidate(listener, Body.GetObject(body1)!, Body.GetObject(body2)!, *baseOffset, *collisionResult);
        }

        return (uint)ValidateResult.AcceptAllContactsForThisBodyPair;
    }

    [UnmanagedCallersOnly]
    private static void OnContactAddedCallback(nint context, nint body1, nint body2, nint manifold, ContactSettings* settings)
    {
        PhysicsSystem listener = DelegateProxies.GetUserData<PhysicsSystem>(context, out _);

        listener.OnContactAdded?.Invoke(
            listener,
            Body.GetObject(body1)!,
            Body.GetObject(body2)!,
            new ContactManifold(manifold),
            ref *settings
            );
    }

    [UnmanagedCallersOnly]
    private static void OnContactPersistedCallback(nint context, nint body1, nint body2, nint manifold, ContactSettings* settings)
    {
        PhysicsSystem listener = DelegateProxies.GetUserData<PhysicsSystem>(context, out _);

        listener.OnContactPersisted?.Invoke(
            listener,
            Body.GetObject(body1)!,
            Body.GetObject(body2)!,
            new ContactManifold(manifold),
            ref *settings
            );
    }

    [UnmanagedCallersOnly]
    private static void OnContactRemovedCallback(nint context, SubShapeIDPair* subShapePair)
    {
        PhysicsSystem listener = DelegateProxies.GetUserData<PhysicsSystem>(context, out _);

        listener.OnContactRemoved?.Invoke(listener, ref Unsafe.AsRef<SubShapeIDPair>(subShapePair));
    }
    #endregion ContactListener

    #region BodyActivationListener
    [UnmanagedCallersOnly]
    private static void OnBodyActivatedCallback(nint context, uint bodyID, ulong bodyUserData)
    {
        PhysicsSystem listener = DelegateProxies.GetUserData<PhysicsSystem>(context, out _);
        listener.OnBodyActivated?.Invoke(listener, bodyID, bodyUserData);
    }

    [UnmanagedCallersOnly]
    private static void OnBodyDeactivatedCallback(nint context, uint bodyID, ulong bodyUserData)
    {
        PhysicsSystem listener = DelegateProxies.GetUserData<PhysicsSystem>(context, out _);
        listener.OnBodyDeactivated?.Invoke(listener, bodyID, bodyUserData);
    }
    #endregion BodyActivationListener
}
