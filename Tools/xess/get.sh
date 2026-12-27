#!/bin/bash
# Fetches Intel's XeSS library (78 MB, not kept in the repository) from Intel's own releases and puts it beside the bridge. Without it the game runs with the ordinary upscaling.
V=3.0.2; SUM=88b8a373f30e33f3558a77a93e634f11b8132fc3047ea1a8edeead32b8471990; D=_downloads/xess; mkdir -p $D/sdk
[ -f $D/sdk.zip ] || curl -L -o $D/sdk.zip https://github.com/intel/xess/releases/download/v$V/XeSS_SDK_$V.zip
echo "$SUM  $D/sdk.zip" | sha256sum -c || exit 1
python -I -c "import zipfile,sys; zipfile.ZipFile(sys.argv[1]).extractall(sys.argv[2])" $D/sdk.zip $D/sdk
cp $D/sdk/bin/libxess.dll Assets/Plugins/x86_64/ && cp $D/sdk/LICENSE.txt Assets/Plugins/x86_64/libxess-LICENSE.txt
