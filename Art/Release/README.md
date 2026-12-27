# NOCTURNE 1.0.0 studio

The stage files are numeric Blender transforms for the exported client meshes. Run all commands in the source root. The offline renderer requires C++17, OpenMP, zlib and the Embree 4 shared library on Linux. For the title plate, install Node.js and @napi-rs/canvas. Point NOC_FONTS to a directory with Barlow Condensed Bold, Inter Bold and DM Mono Regular in the paths used by Art/Titles.cjs. FFmpeg handles the final encode.

## Inventory

```bash
g++ -std=c++17 -O3 -march=native -ffast-math -fopenmp Art/Proof.cpp -o proof -l:libembree4.so.4 -lz
python3 Art/InventoryStage.py Art/Release/sheet.stage Art/Release/patrol.stage inventory.stage
OMP_NUM_THREADS=7 ./proof inventory.stage NOC.png 24 4
```

The generated file is in the source root. Review the transparent edges before replacing Assets/NOC.png. Keep the 4 × 3 tile order. Run the icon test after replacing any artwork.

## Model studies

```bash
OMP_NUM_THREADS=7 ./proof Art/Release/detail.stage helmet.png 15 3 2150
OMP_NUM_THREADS=7 ./proof Art/Release/suit.stage equipment.png 16 3 2400
OMP_NUM_THREADS=7 ./proof Art/Release/hands.stage gloves.png 16 3 1800
OMP_NUM_THREADS=7 ./proof Art/Release/sheet.stage sheet.png 15 3 2320
OMP_NUM_THREADS=7 ./proof Art/Release/patrol.stage patrol.png 17 3 2100
OMP_NUM_THREADS=7 ./proof Art/Release/clothes.stage uniform.png 15 3 1900
```

## Equipment film

```bash
g++ -std=c++17 -O3 -march=native -ffast-math -fopenmp Art/Film.cpp -o film -l:libembree4.so.4 -lz
OMP_NUM_THREADS=6 ./film Art/Release/film.stage 0 384 1 1920 2 | ffmpeg -y -f rawvideo -pix_fmt rgb24 -s 1920x1080 -r 24 -i - -c:v libx264 -preset ultrafast -crf 10 -pix_fmt yuv444p master.mkv
node Art/Titles.cjs title.png
ffmpeg -y -i master.mkv -loop 1 -framerate 24 -i title.png -i Assets/noc-alert.wav -i Assets/noc-sweep.wav -filter_complex "[1:v]format=rgba,fade=t=in:st=11.86:d=0.36:alpha=1,fade=t=out:st=15.35:d=0.62:alpha=1[tt];[0:v][tt]overlay=shortest=1:format=auto,format=yuv420p[v];[2:a]aresample=48000,apad=pad_dur=0.16[a1];[3:a]aresample=48000[a2];[a1][a2]concat=n=2:v=0:a=1,volume=0.94,apad=whole_dur=16[a]" -map '[v]' -map '[a]' -c:v libx264 -preset fast -crf 15 -movflags +faststart -c:a aac -b:a 144k -t 16 Teaser.mp4
```

The cameras and lighting are original studio work. The sound uses the supplied alert and sweep recordings. Identify the images and video as model renders when posting.
