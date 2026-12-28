# NOCTURNE 1.0.0 · Weave · Исходники

В архиве есть четыре готовых комплекта моделей и карт. Исходники используют .NET 10 SDK и локальную установку SPT 4.1.x с BepInEx. В игровой каталог распаковывай только готовый релиз. Файлы текущей версии описаны в WEAVE-RU.md.

## Воспроизведение моделей

Проект клиента встраивает три дополнительных банка сеток, девять уменьшенных карт и четыре набора теней. Основные текстуры LOD0 и геометрия LOD0 лежат отдельно. Сохраняй все файлы одного экспорта вместе. Внутренние метки NOA1 связаны с порядком вершин.

Чтобы заново создать все ассеты, кроме иконок, выполни в каталоге проекта следующую команду. Она заменяет готовые ассеты. Используй Bash, Blender 4.3.2, Python 3 с NumPy и SciPy, ImageMagick 7.

```sh
bash Art/Weave.sh
```

Сценарий использует новый временный каталог для каждой обработки. BuildModels.py готовит LOD0 и границы деталей. Levels.py уменьшает каждую деталь отдельно из исходной модели. Surface.py и LodMaps.sh создают 12 карт. Contact.py рассчитывает тени. ContactBalance.py согласует их по площади поверхности. Затем идут проверки геометрии, материалов и обеих сцен. Старый проект Art/Materials/*.csproj сохраняет только архивный вариант 2K в Legacy2K.

## Иконки и тесты после разрешения компиляции

Для отдельного обновления атласа иконок нужны Embree 4 и zlib. Команды ниже включают компиляцию. Они не требуются для просмотра моделей и рендеров.

```sh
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

Предыдущая сборка Forge Solo проверялась с Blender 4.3.2, Embree 4 и .NET SDK 10. Отдельные тесты используют имитацию Unity. Подробности в QA.txt.
