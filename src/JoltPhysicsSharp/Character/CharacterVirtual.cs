// Copyright (c) Amer Koleci and Contributors.
// Licensed under the MIT License (MIT). See LICENSE in the repository root for more information.

using System.Numerics;
using System.Runtime.InteropServices;
using static JoltPhysicsSharp.JoltApi;

namespace JoltPhysicsSharp;

public sealed partial class CharacterVirtual : CharacterBase
{
    private static readonly JPH_CharacterContactListener_Procs _procs;
    private readonly nint _listenerHandle;
    private readonly nint _listenerUserData;

    public delegate void AdjustBodyVelocityHandler(CharacterVirtual character, in Body body2, ref Vector3 linearVelocity, ref Vector3 angularVelocity);
    public delegate bool ContactValidateHandler(CharacterVirtual character, in CharacterContact contact);
    public delegate bool CharacterContactValidateHandler(CharacterVirtual character, in CharacterContact contact);

    /// <summary>
    /// Callback called when contact is added or persisted.
    /// </summary>
    /// <param name="character">Character that is being solved</param>
    /// <param name="contact">Contact information</param>
    /// <param name="settings">Settings returned by the contact callback to indicate how the character should behave</param>
    public delegate void ContactAddedPersistedHandler(CharacterVirtual character, in CharacterContact contact, ref CharacterContactSettings settings);

    /// <summary>
    /// Callback called whenever the character loses contact with a body.
    /// </summary>
    /// <param name="character">Character that is being solved</param>
    /// <param name="bodyID2">Body ID of body that is being hit</param>
    /// <param name="subShapeID2">Sub shape ID of shape that is being hit</param>
    public delegate void ContactRemovedHandler(CharacterVirtual character, in BodyID bodyID2, SubShapeID subShapeID2);

    public delegate void CharacterContactAddedPersistedHandler(CharacterVirtual character, in CharacterContact contact, ref CharacterContactSettings settings);
    public delegate void CharacterContactRemovedHandler(CharacterVirtual character, CharacterID otherCharacterID, SubShapeID subShapeID2);

    /// <summary>
    /// Called whenever a contact is being used by the solver. Allows the listener to override the resulting character velocity (e.g. by preventing sliding along certain surfaces).
    /// </summary>
    /// <param name="character">Character that is being solved</param>
    /// <param name="bodyID2">Body ID of body that is being hit</param>
    /// <param name="subShapeID2">Sub shape ID of shape that is being hit</param>
    /// <param name="contactPosition">World space contact position</param>
    /// <param name="contactNormal">World space contact normal</param>
    /// <param name="contactVelocity">World space velocity of contact point (e.g. for a moving platform)</param>
    /// <param name="contactMaterial">Material of contact point</param>
    /// <param name="characterVelocity">World space velocity of the character prior to hitting this contact</param>
    /// <param name="ioNewCharacterVelocity">Contains the calculated world space velocity of the character after hitting this contact, this velocity slides along the surface of the contact. Can be modified by the listener to provide an alternative velocity.</param>
    public delegate void ContactSolveHandler(CharacterVirtual character, in BodyID bodyID2, SubShapeID subShapeID2,
        in RVector3 contactPosition,
        in Vector3 contactNormal,
        in Vector3 contactVelocity,
        PhysicsMaterial? contactMaterial,
        in Vector3 characterVelocity,
        ref Vector3 ioNewCharacterVelocity);

    public delegate void CharacterContactSolveHandler(CharacterVirtual character, CharacterVirtual otherCharacter, SubShapeID subShapeID2,
        in RVector3 contactPosition,
        in Vector3 contactNormal,
        in Vector3 contactVelocity,
        PhysicsMaterial? contactMaterial,
        in Vector3 characterVelocity,
        ref Vector3 ioNewCharacterVelocity);

    /// <summary>
    /// Callback to adjust the velocity of a body as seen by the character.
    /// Can be adjusted to e.g. implement a conveyor belt or an inertial dampener system of a sci-fi space ship.
    /// </summary>
    /// <remarks>
    /// Note that body2 is locked during the callback so you can read its properties freely.
    /// </remarks>
    public event AdjustBodyVelocityHandler? OnAdjustBodyVelocity;

    /// <summary>
    /// Checks if a character can collide with specified body. Return true if the contact is valid.
    /// </summary>
    public event ContactValidateHandler? OnContactValidate;

    /// <summary>
    /// Same as <see cref="OnContactValidate"/> but when colliding with a <see cref="CharacterVirtual"/>
    /// </summary>
    public event CharacterContactValidateHandler? OnCharacterContactValidate;

    /// <summary>
    /// Called whenever the character collides with a body for the first time.
    /// </summary>
    public event ContactAddedPersistedHandler? OnContactAdded;

    /// <summary>
    /// Called whenever the character persists colliding with a body.
    /// </summary>
    public event ContactAddedPersistedHandler? OnContactPersisted;

    /// <summary>
    /// Called whenever the character loses contact with a body.
    /// </summary>
    public event ContactRemovedHandler? OnContactRemoved;

    /// <summary>
    /// Same as <see cref="OnContactAdded"/> but when colliding with a <see cref="CharacterVirtual"/>
    /// </summary>
    public event CharacterContactAddedPersistedHandler? OnCharacterContactAdded;

    /// <summary>
    /// Same as <see cref="OnContactPersisted"/> but when colliding with a <see cref="CharacterVirtual"/>
    /// </summary>
    public event CharacterContactAddedPersistedHandler? OnCharacterContactPersisted;

    /// <summary>
    /// Same as <see cref="OnContactRemoved"/> but when colliding with a <see cref="CharacterVirtual"/>
    /// </summary>
    /// <remarks>
    /// Note that otherCharacterID can be the ID of a character that has been deleted.
    /// This happens if the character was in contact with this character during the last update, but has been deleted since.
    /// </remarks>
    public event CharacterContactRemovedHandler? OnCharacterContactRemoved;

    /// <summary>
    /// Called whenever a contact is being used by the solver. Allows the listener to override the resulting character velocity (e.g. by preventing sliding along certain surfaces).
    /// </summary>
    public event ContactSolveHandler? OnContactSolve;

    /// <summary>
    /// Same as <see cref="OnContactSolve"/> but when colliding with a <see cref="CharacterVirtual"/>
    /// </summary>
    public event CharacterContactSolveHandler? OnCharacterContactSolve;

    static unsafe CharacterVirtual()
    {
        _procs = new JPH_CharacterContactListener_Procs
        {
            OnAdjustBodyVelocity = &OnAdjustBodyVelocityCallback,
            OnContactValidate = &OnContactValidateCallback,
            OnCharacterContactValidate = &OnCharacterContactValidateCallback,
            OnContactAdded = &OnContactAddedCallback,
            OnContactPersisted = &OnContactPersistedCallback,
            OnContactRemoved = &OnContactRemovedCallback,
            OnCharacterContactAdded = &OnCharacterContactAddedCallback,
            OnCharacterContactPersisted = &OnCharacterContactPersistedCallback,
            OnCharacterContactRemoved = &OnCharacterContactRemovedCallback,
            OnContactSolve = &OnContactSolveCallback,
            OnCharacterContactSolve = &OnCharacterContactSolveCallback,
        };
        JPH_CharacterContactListener_SetProcs(in _procs);
    }

    public unsafe CharacterVirtual(CharacterVirtualSettings settings, in Vector3 position, in Quaternion rotation, ulong userData, PhysicsSystem system)
        : base(0, true)
    {
        if (DoublePrecision)
            throw new InvalidOperationException($"Double precision is enabled: use constructor with Double3");

        ArgumentNullException.ThrowIfNull(system, nameof(system));
        ObjectDisposedException.ThrowIf(system.IsDisposed, nameof(system));

        JPH_CharacterVirtualSettings nativeSettings;
        settings.ToNative(&nativeSettings);
        Handle = JPH_CharacterVirtual_Create(&nativeSettings, position, rotation, userData, system.Handle);

        _listenerUserData = DelegateProxies.CreateUserData(this, true);
        _listenerHandle = JPH_CharacterContactListener_Create(_listenerUserData);
        JPH_CharacterVirtual_SetListener(Handle, _listenerHandle);
    }

    public unsafe CharacterVirtual(CharacterVirtualSettings settings, in RVector3 position, in Quaternion rotation, ulong userData, PhysicsSystem system)
        : base(0, true)
    {
        if (!DoublePrecision)
            throw new InvalidOperationException($"Double precision is disabled: use constructor with Vector3");

        ArgumentNullException.ThrowIfNull(system, nameof(system));
        ObjectDisposedException.ThrowIf(system.IsDisposed, nameof(system));

        JPH_CharacterVirtualSettings nativeSettings;
        settings.ToNative(&nativeSettings);
        Handle = JPH_CharacterVirtual_Create(&nativeSettings, position, rotation, userData, system.Handle);

        _listenerUserData = DelegateProxies.CreateUserData(this, true);
        _listenerHandle = JPH_CharacterContactListener_Create(_listenerUserData);
        JPH_CharacterVirtual_SetListener(Handle, _listenerHandle);
    }

    internal CharacterVirtual(nint handle, bool owns)
        : base(handle, owns)
    {
    }

    protected override void DisposeNative()
    {
        DelegateProxies.GetUserData<CharacterVirtual>(_listenerUserData, out GCHandle gch);
        JPH_CharacterVirtual_SetListener(Handle, 0);
        JPH_CharacterContactListener_Destroy(_listenerHandle);
        base.DisposeNative();
        gch.Free();
    }

    public void SetCharacterVsCharacterCollision(CharacterVsCharacterCollision? characterVsCharacterCollision)
    {
        if (characterVsCharacterCollision is not null)
        {
            JPH_CharacterVirtual_SetCharacterVsCharacterCollision(Handle, characterVsCharacterCollision.Handle);
        }
        else
        {
            JPH_CharacterVirtual_SetCharacterVsCharacterCollision(Handle, 0);
        }
    }

    public CharacterID ID => JPH_CharacterVirtual_GetID(Handle);

    public Vector3 LinearVelocity
    {
        get
        {
            JPH_CharacterVirtual_GetLinearVelocity(Handle, out Vector3 result);
            return result;
        }
        set
        {
            JPH_CharacterVirtual_SetLinearVelocity(Handle, in value);
        }
    }

    public Vector3 Position
    {
        get
        {
            if (DoublePrecision)
                throw new InvalidOperationException($"Double precision is enabled: use {nameof(RPosition)}");

            JPH_CharacterVirtual_GetPosition(Handle, out Vector3 result);
            return result;
        }
        set
        {
            if (DoublePrecision)
                throw new InvalidOperationException($"Double precision is enabled: use {nameof(RPosition)}");

            JPH_CharacterVirtual_SetPosition(Handle, in value);
        }
    }

    public RVector3 RPosition
    {
        get
        {
            if (!DoublePrecision)
                throw new InvalidOperationException($"Double precision is disabled: use {nameof(Position)}");

            JPH_CharacterVirtual_GetPosition(Handle, out RVector3 result);
            return result;
        }
        set
        {
            if (!DoublePrecision)
                throw new InvalidOperationException($"Double precision is disabled: use {nameof(Position)}");

            JPH_CharacterVirtual_SetPosition(Handle, in value);
        }
    }

    public Quaternion Rotation
    {
        get
        {
            JPH_CharacterVirtual_GetRotation(Handle, out Quaternion result);
            return result;
        }
        set
        {
            JPH_CharacterVirtual_SetRotation(Handle, in value);
        }
    }

    public unsafe Matrix4x4 WorldTransform
    {
        get
        {
            if (DoublePrecision)
                throw new InvalidOperationException($"Double precision is enabled: use {nameof(RWorldTransform)}");

            Mat4 joltMatrix;
            JPH_CharacterVirtual_GetWorldTransform(Handle, &joltMatrix);
            return joltMatrix.FromJolt();
        }
    }

    public RMatrix4x4 RWorldTransform
    {
        get
        {
            if (!DoublePrecision)
                throw new InvalidOperationException($"Double precision is disabled: use {nameof(WorldTransform)}");

            JPH_CharacterVirtual_GetWorldTransform(Handle, out RMatrix4x4 result);
            return result;
        }
    }

    public unsafe Matrix4x4 CenterOfMassTransform
    {
        get
        {
            if (DoublePrecision)
                throw new InvalidOperationException($"Double precision is enabled: use {nameof(RCenterOfMassTransform)}");

            Mat4 joltMatrix;
            JPH_CharacterVirtual_GetCenterOfMassTransform(Handle, &joltMatrix);
            return joltMatrix.FromJolt();
        }
    }

    public RMatrix4x4 RCenterOfMassTransform
    {
        get
        {
            if (!DoublePrecision)
                throw new InvalidOperationException($"Double precision is disabled: use {nameof(CenterOfMassTransform)}");

            JPH_CharacterVirtual_GetCenterOfMassTransform(Handle, out RMatrix4x4 result);
            return result;
        }
    }

    public float Mass
    {
        get => JPH_CharacterVirtual_GetMass(Handle);
        set => JPH_CharacterVirtual_SetMass(Handle, value);
    }

    public float MaxStrength
    {
        get => JPH_CharacterVirtual_GetMaxStrength(Handle);
        set => JPH_CharacterVirtual_SetMaxStrength(Handle, value);
    }

    public float PenetrationRecoverySpeed
    {
        get => JPH_CharacterVirtual_GetPenetrationRecoverySpeed(Handle);
        set => JPH_CharacterVirtual_SetPenetrationRecoverySpeed(Handle, value);
    }

    public bool EnhancedInternalEdgeRemoval
    {
        get => JPH_CharacterVirtual_GetEnhancedInternalEdgeRemoval(Handle);
        set => JPH_CharacterVirtual_SetEnhancedInternalEdgeRemoval(Handle, value);
    }

    public float CharacterPadding
    {
        get => JPH_CharacterVirtual_GetCharacterPadding(Handle);
    }

    public uint MaxNumHits
    {
        get => JPH_CharacterVirtual_GetMaxNumHits(Handle);
        set => JPH_CharacterVirtual_SetMaxNumHits(Handle, value);
    }

    public float HitReductionCosMaxAngle
    {
        get => JPH_CharacterVirtual_GetHitReductionCosMaxAngle(Handle);
        set => JPH_CharacterVirtual_SetHitReductionCosMaxAngle(Handle, value);
    }

    public bool MaxHitsExceeded
    {
        get => JPH_CharacterVirtual_GetMaxHitsExceeded(Handle);
    }

    public Vector3 ShapeOffset
    {
        get
        {
            JPH_CharacterVirtual_GetShapeOffset(Handle, out Vector3 result);
            return result;
        }
        set => JPH_CharacterVirtual_SetShapeOffset(Handle, in value);
    }

    public ulong UserData
    {
        get => JPH_CharacterVirtual_GetUserData(Handle);
        set => JPH_CharacterVirtual_SetUserData(Handle, value);
    }

    public BodyID InnerBodyID
    {
        get => JPH_CharacterVirtual_GetInnerBodyID(Handle);
    }

    public void Update(float deltaTime,
        in ObjectLayer layer,
        PhysicsSystem physicsSystem,
        TempAllocator tempAllocator,
        BodyFilter? bodyFilter = default, ShapeFilter? shapeFilter = default)
    {
        JPH_CharacterVirtual_Update(Handle,
            deltaTime,
            layer.Value,
            physicsSystem.Handle,
            bodyFilter?.Handle ?? 0,
            shapeFilter?.Handle ?? 0,
            tempAllocator.Handle
            );
    }

    public unsafe void ExtendedUpdate(float deltaTime,
        ExtendedUpdateSettings settings,
        in ObjectLayer layer,
        PhysicsSystem physicsSystem,
        TempAllocator tempAllocator,
        BodyFilter? bodyFilter = default,
        ShapeFilter? shapeFilter = default)
    {
        JPH_CharacterVirtual_ExtendedUpdate(Handle, deltaTime,
            &settings,
            layer.Value,
            physicsSystem.Handle,
            bodyFilter?.Handle ?? 0,
            shapeFilter?.Handle ?? 0,
            tempAllocator.Handle
            );
    }

    public void RefreshContacts(in ObjectLayer layer,
        PhysicsSystem physicsSystem,
        TempAllocator tempAllocator,
        BodyFilter? bodyFilter = default,
        ShapeFilter? shapeFilter = default)
    {
        JPH_CharacterVirtual_RefreshContacts(Handle,
            layer.Value,
            physicsSystem.Handle,
            bodyFilter?.Handle ?? 0,
            shapeFilter?.Handle ?? 0,
            tempAllocator.Handle
            );
    }

    public Vector3 CancelVelocityTowardsSteepSlopes(in Vector3 desiredVelocity)
    {
        JPH_CharacterVirtual_CancelVelocityTowardsSteepSlopes(Handle, in desiredVelocity, out Vector3 velocity);
        return velocity;
    }

    public void CancelVelocityTowardsSteepSlopes(in Vector3 desiredVelocity, out Vector3 velocity)
    {
        JPH_CharacterVirtual_CancelVelocityTowardsSteepSlopes(Handle, in desiredVelocity, out velocity);
    }

    public void StartTrackingContactChanges()
    {
        JPH_CharacterVirtual_StartTrackingContactChanges(Handle);
    }

    public void FinishTrackingContactChanges()
    {
        JPH_CharacterVirtual_FinishTrackingContactChanges(Handle);
    }

    public bool CanWalkStairs(in Vector3 linearVelocity)
    {
        return JPH_CharacterVirtual_CanWalkStairs(Handle, in linearVelocity);
    }

    public bool WalkStairs(float deltaTime,
        in Vector3 stepUp,
        in Vector3 stepForward,
        in Vector3 stepForwardTest,
        in Vector3 stepDownExtra,
        in ObjectLayer layer,
        PhysicsSystem system,
        TempAllocator tempAllocator,
        BodyFilter? bodyFilter = default,
        ShapeFilter? shapeFilter = default)
    {
        return JPH_CharacterVirtual_WalkStairs(Handle, deltaTime,
            in stepUp, in stepForward, in stepForwardTest, in stepDownExtra,
            in layer, system.Handle,
            bodyFilter?.Handle ?? 0,
            shapeFilter?.Handle ?? 0,
            tempAllocator.Handle
            );
    }

    public bool StickToFloor(
        in Vector3 stepDown,
        in ObjectLayer layer,
        PhysicsSystem system,
        TempAllocator tempAllocator,
        BodyFilter? bodyFilter = default,
        ShapeFilter? shapeFilter = default)
    {
        return JPH_CharacterVirtual_StickToFloor(Handle,
            in stepDown,
            in layer,
            system.Handle,
            bodyFilter?.Handle ?? 0,
            shapeFilter?.Handle ?? 0,
            tempAllocator.Handle
            );
    }

    public void UpdateGroundVelocity()
    {
        JPH_CharacterVirtual_UpdateGroundVelocity(Handle);
    }

    public bool SetShape(float deltaTime,
        Shape shape,
        float maxPenetrationDepth,
        in ObjectLayer layer,
        PhysicsSystem system,
        TempAllocator tempAllocator,
        BodyFilter? bodyFilter = default,
        ShapeFilter? shapeFilter = default)
    {
        return JPH_CharacterVirtual_SetShape(Handle,
            shape.Handle,
            maxPenetrationDepth,
            layer.Value,
            system.Handle,
            bodyFilter?.Handle ?? 0,
            shapeFilter?.Handle ?? 0,
            tempAllocator.Handle
            );
    }

    public void SetInnerBodyShape(Shape shape)
    {
        JPH_CharacterVirtual_SetInnerBodyShape(Handle, shape.Handle);
    }

    public int GetNumActiveContacts()
    {
        return JPH_CharacterVirtual_GetNumActiveContacts(Handle);
    }

    public CharacterContact GetActiveContact(int index)
    {
        CharacterContact result = new();
        ReadActiveContact(index, ref result);
        return result;
    }

    public void GetActiveContact(int index, out CharacterContact contact)
    {
        contact = default;
        ReadActiveContact(index, ref contact);
    }

    public void GetActiveContacts(CharacterContact[] contacts)
    {
        for (int i = 0; i < contacts.Length; i++)
        {
            ReadActiveContact(i, ref contacts[i]);
        }
    }

    public void GetActiveContacts(Span<CharacterContact> contacts)
    {
        for (int i = 0; i < contacts.Length; i++)
        {
            ReadActiveContact(i, ref contacts[i]);
        }
    }

    private unsafe void ReadActiveContact(int index, ref CharacterContact contact)
    {
        if (DoublePrecision)
        {
            JPH_CharacterContactDouble native = default;
            JPH_CharacterVirtual_GetActiveContact(Handle, index, &native);
            contact.FromNative(&native);
        }
        else
        {
            JPH_CharacterContact native = default;
            JPH_CharacterVirtual_GetActiveContact(Handle, index, &native);
            contact.FromNative(&native);
        }
    }

    public IEnumerable<CharacterContact> GetActiveContacts()
    {
        int count = GetNumActiveContacts();
        for (int i = 0; i < count; i++)
        {
            yield return GetActiveContact(i);
        }
    }

    public bool HasCollidedWith(in BodyID bodyID)
    {
        return JPH_CharacterVirtual_HasCollidedWithBody(Handle, in bodyID);
    }

    public bool HasCollidedWith(CharacterID characterID)
    {
        return JPH_CharacterVirtual_HasCollidedWith(Handle, characterID);
    }

    public bool HasCollidedWith(CharacterVirtual other)
    {
        return JPH_CharacterVirtual_HasCollidedWithCharacter(Handle, other.Handle);
    }

    internal static CharacterVirtual? GetObject(nint handle)
    {
        return GetOrAddObject(handle, (nint h) => new CharacterVirtual(h, false));
    }

    #region CharacterContactListener
    private static unsafe RVector3 ReadRVec3(void* value)
    {
        return DoublePrecision ? *(RVector3*)value : new RVector3(*(Vector3*)value);
    }

    [UnmanagedCallersOnly]
    private static unsafe void OnAdjustBodyVelocityCallback(nint context,
        nint character, nint body2, Vector3* ioLinearVelocity, Vector3* ioAngularVelocity)
    {
        CharacterVirtual listener = DelegateProxies.GetUserData<CharacterVirtual>(context, out _);

        if (listener.OnAdjustBodyVelocity != null)
        {
            Vector3 linearVelocity = *ioLinearVelocity;
            Vector3 angularVelocity = *ioAngularVelocity;
            listener.OnAdjustBodyVelocity(listener, Body.GetObject(body2)!, ref linearVelocity, ref angularVelocity);
            *ioLinearVelocity = linearVelocity;
            *ioAngularVelocity = angularVelocity;
        }
    }

    [UnmanagedCallersOnly]
    private static unsafe Bool8 OnContactValidateCallback(nint context, nint character, JPH_CharacterContact* pContact)
    {
        CharacterVirtual listener = DelegateProxies.GetUserData<CharacterVirtual>(context, out _);

        if (listener.OnContactValidate != null)
        {
            CharacterContact contact = default;
            contact.FromNative(pContact);
            return listener.OnContactValidate(listener, contact);
        }

        return true;
    }

    [UnmanagedCallersOnly]
    private static unsafe Bool8 OnCharacterContactValidateCallback(nint context, nint character, JPH_CharacterContact* pContact)
    {
        CharacterVirtual listener = DelegateProxies.GetUserData<CharacterVirtual>(context, out _);

        if (listener.OnCharacterContactValidate != null)
        {
            CharacterContact contact = default;
            contact.FromNative(pContact);
            return listener.OnCharacterContactValidate(listener, contact);
        }

        return true;
    }

    [UnmanagedCallersOnly]
    private static unsafe void OnContactAddedCallback(nint context, nint character, JPH_CharacterContact* pContact, CharacterContactSettings* ioSettings)
    {
        CharacterVirtual listener = DelegateProxies.GetUserData<CharacterVirtual>(context, out _);

        if (listener.OnContactAdded != null)
        {
            CharacterContact contact = default;
            contact.FromNative(pContact);

            CharacterContactSettings settings = *ioSettings;
            listener.OnContactAdded(listener, in contact, ref settings);
            *ioSettings = settings;
        }
    }

    [UnmanagedCallersOnly]
    private static unsafe void OnContactPersistedCallback(nint context, nint character, JPH_CharacterContact* pContact, CharacterContactSettings* ioSettings)
    {
        CharacterVirtual listener = DelegateProxies.GetUserData<CharacterVirtual>(context, out _);

        if (listener.OnContactPersisted != null)
        {
            CharacterContact contact = default;
            contact.FromNative(pContact);

            CharacterContactSettings settings = *ioSettings;
            listener.OnContactPersisted(listener, in contact, ref settings);
            *ioSettings = settings;
        }
    }

    [UnmanagedCallersOnly]
    private static void OnContactRemovedCallback(nint context, nint character,
        BodyID bodyID2, SubShapeID subShapeID2)
    {
        CharacterVirtual listener = DelegateProxies.GetUserData<CharacterVirtual>(context, out _);

        listener.OnContactRemoved?.Invoke(listener, bodyID2, subShapeID2);
    }

    [UnmanagedCallersOnly]
    private static unsafe void OnCharacterContactAddedCallback(nint context, nint character, JPH_CharacterContact* pContact, CharacterContactSettings* ioSettings)
    {
        CharacterVirtual listener = DelegateProxies.GetUserData<CharacterVirtual>(context, out _);

        if (listener.OnCharacterContactAdded != null)
        {
            CharacterContact contact = default;
            contact.FromNative(pContact);

            CharacterContactSettings settings = *ioSettings;
            listener.OnCharacterContactAdded(GetObject(character)!, in contact, ref settings);
            *ioSettings = settings;
        }
    }

    [UnmanagedCallersOnly]
    private static unsafe void OnCharacterContactPersistedCallback(nint context, nint character, JPH_CharacterContact* pContact, CharacterContactSettings* ioSettings)
    {
        CharacterVirtual listener = DelegateProxies.GetUserData<CharacterVirtual>(context, out _);

        if (listener.OnCharacterContactPersisted != null)
        {
            CharacterContact contact = default;
            contact.FromNative(pContact);

            CharacterContactSettings settings = *ioSettings;

            listener.OnCharacterContactPersisted(GetObject(character)!, in contact, ref settings);
            *ioSettings = settings;
        }
    }

    [UnmanagedCallersOnly]
    private static unsafe void OnCharacterContactRemovedCallback(nint context, nint character,
        CharacterID otherCharacterID,
        SubShapeID subShapeID2)
    {
        CharacterVirtual listener = DelegateProxies.GetUserData<CharacterVirtual>(context, out _);

        listener.OnCharacterContactRemoved?.Invoke(listener, otherCharacterID, subShapeID2);
    }

    [UnmanagedCallersOnly]
    private static unsafe void OnContactSolveCallback(nint context, nint character,
        BodyID bodyID2, SubShapeID subShapeID2,
        void* contactPosition, // JPH_RVec3
        Vector3* contactNormal,
        Vector3* contactVelocity,
        PhysicsMaterial contactMaterial,
        Vector3* characterVelocity,
        Vector3* ioNewCharacterVelocity)
    {
        CharacterVirtual listener = DelegateProxies.GetUserData<CharacterVirtual>(context, out _);

        if (listener.OnContactSolve != null)
        {
            Vector3 newCharacterVelocity = *ioNewCharacterVelocity;
            listener.OnContactSolve(listener, bodyID2, subShapeID2,
                ReadRVec3(contactPosition),
                *contactNormal,
                *contactVelocity,
                contactMaterial,
                *characterVelocity,
                ref newCharacterVelocity);

            *ioNewCharacterVelocity = newCharacterVelocity;
        }
    }

    [UnmanagedCallersOnly]
    private static unsafe void OnCharacterContactSolveCallback(nint context, nint character,
        nint otherCharacter,
        SubShapeID subShapeID2,
        void* contactPosition, // JPH_RVec3
        Vector3* contactNormal,
        Vector3* contactVelocity,
        PhysicsMaterial contactMaterial,
        Vector3* characterVelocity,
        Vector3* ioNewCharacterVelocity)
    {
        CharacterVirtual listener = DelegateProxies.GetUserData<CharacterVirtual>(context, out _);

        if (listener.OnCharacterContactSolve != null)
        {
            Vector3 newCharacterVelocity = *ioNewCharacterVelocity;
            listener.OnCharacterContactSolve(listener, GetObject(otherCharacter)!,
                subShapeID2,
                ReadRVec3(contactPosition),
                *contactNormal,
                *contactVelocity,
                contactMaterial,
                *characterVelocity,
                ref newCharacterVelocity);

            *ioNewCharacterVelocity = newCharacterVelocity;
        }
    }
    #endregion
}

public struct CharacterContactSettings
{
    public Bool8 CanPushCharacter;
    public Bool8 CanReceiveImpulses;
}
