# NOCTURNE 1.0.0 · Forge Solo

Это полное дерево исходников. Для сборки нужны .NET 10 SDK и локальная установка SPT 4.1.x с BepInEx. В игровой каталог распаковывай только готовый релиз.

В комплекте уже есть собранные модели и текстуры. При сборке клиента файл `Assets/nocturne.lod` встраивается в `Nocturne.dll`. Его не нужно копировать в игровой каталог.

Для пересборки моделей выполни в корне исходников следующие команды.

```sh
blender -b -t 7 --python-exit-code 1 --python Art/BuildModels.py
blender -b -t 7 --python-exit-code 1 --python Art/BuildModels.py -- --distant
python3 Art/Reproject.py --write
dotnet run -c Release --project Art/Materials -- Assets
python3 Art/InventoryStage.py Art/Release/sheet.stage Art/Release/patrol.stage Art/Release/inventory.stage
g++ -std=c++17 -O3 -march=native -ffast-math -fopenmp Art/Proof.cpp -o proof -lembree4 -lz
./proof Art/Release/inventory.stage Assets/NOC.png 24 6
python3 Tests/assets.py
python3 Tests/contour.py --reference
python3 Tests/drape.py
blender -b --python-exit-code 1 --python Tests/clearance.py
dotnet run -c Release --project RaidTests
dotnet run -c Release --project MenuTests
dotnet run -c Release --project OutfitTests -- Assets
dotnet run -c Release --project IconTests -- Assets
dotnet run -c Release --project ReceiverTests
```

Сборка проверялась с Blender 4.3.2, Embree 4 и .NET SDK 10. Отдельные тесты используют имитацию Unity. Подробности в QA.txt.
