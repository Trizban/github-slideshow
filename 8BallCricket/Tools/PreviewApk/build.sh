#!/usr/bin/env bash
# Builds ../../Builds/8BallCricket-preview.apk without Unity or Gradle.
# Needs: .NET 8 SDK, JDK, npm, and (Ubuntu) apt install aapt apksigner zipalign dalvik-exchange android-sdk-platform-23
# KEYSTORE (default ./preview.keystore, created if missing) must be kept to install updates over an older copy.
set -euo pipefail
cd "$(dirname "$0")"
PLATFORM=${ANDROID_JAR:-/usr/lib/android-sdk/platforms/android-23/android.jar}
KEYSTORE=${KEYSTORE:-$PWD/preview.keystore}
THREE=0.188.0
WORK=$PWD/obj/apk
OUT=$PWD/../../Builds
rm -rf "$WORK"; mkdir -p "$WORK/classes" "$WORK/assets/www/three" "$OUT"

dotnet publish -c Release -v q --nologo -clp:ErrorsOnly
cp -r bin/Release/net8.0/publish/wwwroot/. "$WORK/assets/www/"
# aapt skips asset folders that start with an underscore.
mv "$WORK/assets/www/_framework" "$WORK/assets/www/framework"
sed -i 's#./_framework/#./framework/#' "$WORK/assets/www/main.js"
(cd "$WORK" && npm pack --silent "three@$THREE" >/dev/null && tar xzf three-*.tgz)
cp "$WORK"/package/build/three.{module,core}.js "$WORK/package/LICENSE" "$WORK/assets/www/three/"

javac --release 8 -Xlint:-options -cp "$PLATFORM" -d "$WORK/classes" $(find android/src -name '*.java')
dalvik-exchange --dex --min-sdk-version=26 --output="$WORK/classes.dex" "$WORK/classes"
aapt package -f -M android/AndroidManifest.xml -S android/res -A "$WORK/assets" -I "$PLATFORM" -F "$WORK/raw.apk"
(cd "$WORK" && aapt add raw.apk classes.dex >/dev/null)
zipalign -f 4 "$WORK/raw.apk" "$WORK/aligned.apk"
if [ ! -f "$KEYSTORE" ]; then
  keytool -genkeypair -keystore "$KEYSTORE" -storepass preview -keypass preview -alias preview \
    -keyalg RSA -keysize 2048 -validity 10000 -dname "CN=8 Ball Cricket Preview" 2>/dev/null
fi
apksigner sign --min-sdk-version 26 --ks "$KEYSTORE" --ks-pass pass:preview --out "$OUT/8BallCricket-preview.apk" "$WORK/aligned.apk"
rm -f "$OUT/8BallCricket-preview.apk.idsig"
apksigner verify --min-sdk-version 26 "$OUT/8BallCricket-preview.apk"
ls -la "$OUT/8BallCricket-preview.apk"
