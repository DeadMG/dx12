# Streamline

C# bindings for the [NVIDIA Streamline SDK](https://github.com/NVIDIA-RTX/Streamline), written against the
**2.14.16** headers (`Consts.kSDKVersion`).

## Layout

- `Native/` is a 1:1 binding of the C++ headers. Names match the headers (`slInit`, `DLSSDOptions`,
  `kBufferTypeDepth`...) so the NVIDIA programming guides apply directly.
  - `SL` holds the core exports of `sl.interposer.dll` (`sl_core_api.h`).
  - `Native/Features/` holds each feature's structs and its functions (`DLSS`, `DLSSD` for Ray Reconstruction,
    `DLSSG`, `Reflex`, `PCL`, `NIS`, `DeepDVC`, `DirectSR`, `NvPerf`). Feature functions are looked up with
    `slGetFeatureFunction` on first use and cached, like the headers' `SL_FEATURE_FUN_IMPORT_STATIC`, so they
    work only after `slSetD3DDevice`.
- `StreamlineSession` is a small managed wrapper: it fills in `Preferences` from `StreamlineOptions`, keeps the
  native strings alive, calls `slInit` and calls `slShutdown` on dispose. It turns on
  `eUseFrameBasedResourceTagging` by default, so use `slSetTagForFrame` rather than the deprecated `slSetTag`.
- `Result.ThrowIfFailed()` turns a failed `Result` into a `StreamlineException`.

## Interop rules

The assembly has `[DisableRuntimeMarshalling]`: every struct is blittable and passed by pointer. Structs are
laid out exactly as the C++ ones (`bool` is one byte, `sl::float4x4` is `System.Numerics.Matrix4x4`, row major).
Create structs with `new T()`, not `default`: the parameterless constructor fills in the `BaseStructure` header
(GUID and version) and the headers' default values. To chain an optional struct, point `Base.next` at it.

`FrameToken` is opaque: keep the `FrameToken*` from `slGetNewFrameToken` and pass it back as is.

## Runtime files

The binaries are not in this repository. The first build downloads the SDK release from GitHub, checks its hash and
copies the files that Ray Reconstruction needs next to the executable: `sl.interposer.dll`, `sl.common.dll`,
`sl.dlss_d.dll` and `nvngx_dlssd.dll`. To load another feature, add its files to `StreamlineBinary` in
`Streamline.csproj`.

These are the signed release binaries. Production builds should also verify `sl.interposer.dll`'s signature before
loading it (see `sl_security.h`).
