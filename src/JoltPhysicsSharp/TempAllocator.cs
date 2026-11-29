// Copyright (c) Amer Koleci and Contributors.
// Licensed under the MIT License (MIT). See LICENSE in the repository root for more information.

using static JoltPhysicsSharp.JoltApi;

namespace JoltPhysicsSharp;

public sealed class TempAllocator : NativeObject
{
    internal TempAllocator(nint handle, bool ownsHandle = true)
        : base(handle, ownsHandle)
    {
    }

    public static TempAllocator CreateDefault() => new(JPH_TempAllocator_CreateDefault(), true);
    public static TempAllocator CreateImpl(uint size) => new(JPH_TempAllocatorImpl_Create(size), true);
    public static TempAllocator CreateImplWithMallocFallback(uint size) => new(JPH_TempAllocatorImplWithMallocFallback_Create(size), true);
    public static TempAllocator CreateMalloc() => new(JPH_TempAllocatorMalloc_Create(), true);

    protected override void DisposeNative()
    {
        JPH_TempAllocator_Destroy(Handle);
    }
}
