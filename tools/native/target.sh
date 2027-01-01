# . ../native/target.sh   For a C build whose Blood arguments name another system than Linux: sets its target and flags.
# The compiler is the clang of this computer, so windows-x64 and android-arm64 build on Linux, and the Apple targets on a Mac.
case "$*" in
*windows-x64*)
    target=windows-x64
    kit=${XWIN_CACHE_DIR:-$HOME/.cache/cargo-xwin}/xwin
    # The vector functions come from the headers of Clang, so its folder is first.
    flags=(--target=x86_64-pc-windows-msvc -msse4.1 -fms-runtime-lib=dll -Wno-deprecated-declarations -D_ALLOW_COMPILER_AND_STL_VERSION_MISMATCH -D_CRT_USE_BUILTIN_OFFSETOF
           -isystem "$(clang -print-resource-dir)/include" -isystem "$kit/crt/include" -isystem "$kit/sdk/include/ucrt" -isystem "$kit/sdk/include/shared" -isystem "$kit/sdk/include/um") ;;
*macos-arm64*)
    target=macos-arm64
    flags=(-arch arm64 -mmacosx-version-min=15.0) ;;
*android-arm64*)
    target=android-arm64
    ndk=${ANDROID_NDK_HOME:-${ANDROID_HOME:-$HOME/Android/Sdk}/ndk/28.2.13676358}
    # The compiler of Google. The code of Clang 23 stops the ARM translator of the Android emulator.
    PATH=$ndk/toolchains/llvm/prebuilt/linux-x86_64/bin:$PATH
    flags=(--target=aarch64-linux-android28 -fPIC) ;;
*ios-arm64*)
    target=ios-arm64
    flags=(-target arm64-apple-ios17.4 -isysroot "$(xcrun --sdk iphoneos --show-sdk-path)") ;;
*ios-sim-arm64*)
    target=ios-sim-arm64
    flags=(-target arm64-apple-ios17.4-simulator -isysroot "$(xcrun --sdk iphonesimulator --show-sdk-path)") ;;
esac
command -v sha256sum >/dev/null || sha256sum() { shasum -a 256 "$@"; }
# The archiver of Xcode has another name.
command -v llvm-ar > /dev/null || llvm-ar() { ar "$@"; }
