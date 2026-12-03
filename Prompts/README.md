# Промты для генерации ассетов «КОРДОН»

Один файл = один ассет = один вызов `execute_blender_code`. Формат повторяет рабочий пайплайн:
очистка сцены → геометрия → материалы → финализация → `blender/<Asset>.py` + `.blend` + FBX + GLB.

Общие правила — `AGENTS.md`; **единственный источник габаритов, материалов и узлов — `Doc/05_Asset_List_Blender.md`** (этот файл дублирует размеры только для удобства и ведёт статусы/промты). Геймплейный цикл и баланс — `Doc/06_Gameplay_Loop_and_Progression.md`; привязки предмет↔ассет↔скрипт — `Doc/10_CrossReference.md`.

**Всего ассетов в реестре:** 78 · **готово:** 28 (8 интерьера + 2 персонажа + 17 P0 + колун) · **в очереди:** 50 · **промты:** 78/78

## Приоритет 0 — критические пропсы

Закрывают разрывы, из-за которых базовый цикл и финал были неиграбельны на бумаге. Спеки — `Doc/05 §2`.

| Ассет | Габарит, м | Трис | Статус | Промт |
| :--- | :--- | ---: | :--- | :--- |
| `SM_HandSaw_01` | 0.18 × 0.7 × 0.12 | 1800 | ✅ готов | [SM_HandSaw_01.md](00_Priority/SM_HandSaw_01.md) |
| `SM_Deadfall_01` | 0.4 × 2.2 × 0.35 | 2600 | ✅ готов | [SM_Deadfall_01.md](00_Priority/SM_Deadfall_01.md) |
| `SM_DryingRack_01` | 1.2 × 0.35 × 1.1 | 3200 | ✅ готов | [SM_DryingRack_01.md](00_Priority/SM_DryingRack_01.md) |
| `SM_DriveBelt_01` | 0.3 × 0.3 × 0.04 | 1200 | ✅ готов | [SM_DriveBelt_01.md](00_Priority/SM_DriveBelt_01.md) |
| `SM_GlowPlug_01` | 0.03 × 0.03 × 0.1 | 800 | ✅ готов | [SM_GlowPlug_01.md](00_Priority/SM_GlowPlug_01.md) |
| `SM_RadioBattery_01` | 0.22 × 0.14 × 0.26 | 1800 | ✅ готов | [SM_RadioBattery_01.md](00_Priority/SM_RadioBattery_01.md) |
| `SM_InstructionPlate_01` | 0.3 × 0.01 × 0.22 | 300 | ✅ готов | [SM_InstructionPlate_01.md](00_Priority/SM_InstructionPlate_01.md) |
| `SM_KeyTag_01` | 0.06 × 0.01 × 0.035 | 200 | ✅ готов | [SM_KeyTag_01.md](00_Priority/SM_KeyTag_01.md) |
| `SM_Matches_01` | 0.05 × 0.035 × 0.015 | 300 | ✅ готов | [SM_Matches_01.md](00_Priority/SM_Matches_01.md) |
| `SM_ToolRoll_01` | 0.35 × 0.1 × 0.08 | 2200 | ✅ готов | [SM_ToolRoll_01.md](00_Priority/SM_ToolRoll_01.md) |
| `SM_Mittens_01` | 0.24 × 0.08 × 0.26 | 1800 | ✅ готов | [SM_Mittens_01.md](00_Priority/SM_Mittens_01.md) |
| `SM_Bandage_01` | 0.1 × 0.1 × 0.06 | 600 | ✅ готов | [SM_Bandage_01.md](00_Priority/SM_Bandage_01.md) |
| `SM_SnareLoop_01` | 0.14 × 0.14 × 0.05 | 1200 | ✅ готов | [SM_SnareLoop_01.md](00_Priority/SM_SnareLoop_01.md) |
| `SM_AmmoBox_01` | 0.22 × 0.14 × 0.08 | 1200 | ✅ готов | [SM_AmmoBox_01.md](00_Priority/SM_AmmoBox_01.md) |
| `SM_CanOfStew_01` | 0.1 × 0.1 × 0.12 | 800 | ✅ готов | [SM_CanOfStew_01.md](00_Priority/SM_CanOfStew_01.md) |
| `SM_GrainBag_01` | 0.18 × 0.1 × 0.26 | 1000 | ✅ готов | [SM_GrainBag_01.md](00_Priority/SM_GrainBag_01.md) |
| `SM_Barometer_01` | 0.14 × 0.05 × 0.14 | 2500 | ✅ готов | [SM_Barometer_01.md](00_Priority/SM_Barometer_01.md) |

**Повторное использование:** `SM_FuelCanister_01` (керосин/ДТ), `SM_SledgeWagon_01` (вагончик-бытовка),
`SM_Anemometer_01` (с флюгером), `SM_AntennaMast_01` (отдельно от `SM_WeatherStation_01`).

## Приоритет 1 — интерьер кордона

| Ассет | Габарит, м | Трис | Статус | Промт |
| :--- | :--- | ---: | :--- | :--- |
| `SM_RangerStove_01` | 0.65 × 0.85 × 2.1 | 9000 | ✅ готов | [SM_RangerStove_01.md](01_Priority/SM_RangerStove_01.md) |
| `SM_FirewoodRack_01` | 1.6 × 0.55 × 1.4 | 8000 | ✅ готов | [SM_FirewoodRack_01.md](01_Priority/SM_FirewoodRack_01.md) |
| `SM_BirchLog_01` | 0.14 × 0.45 × 0.12 | 1600 | ✅ готов | [SM_BirchLog_01.md](01_Priority/SM_BirchLog_01.md) |
| `SM_KeroseneLamp_01` | 0.18 × 0.18 × 0.34 | 6000 | ✅ готов | [SM_KeroseneLamp_01.md](01_Priority/SM_KeroseneLamp_01.md) |
| `SM_RadioKarat_01` | 0.38 × 0.24 × 0.16 | 7000 | ✅ готов | [SM_RadioKarat_01.md](01_Priority/SM_RadioKarat_01.md) |
| `SM_GunSafe_01` | 0.45 × 0.35 × 1.35 | 6000 | ✅ готов | [SM_GunSafe_01.md](01_Priority/SM_GunSafe_01.md) |
| `SM_WoodenTable_01` | 1.4 × 0.8 × 0.76 | 4000 | ✅ готов | [SM_WoodenTable_01.md](01_Priority/SM_WoodenTable_01.md) |
| `SM_WallThermometer_01` | 0.08 × 0.03 × 0.35 | 9000 | ✅ готов | [SM_WallThermometer_01.md](01_Priority/SM_WallThermometer_01.md) |

## Приоритет 2 — лес и навигация

| Ассет | Габарит, м | Трис | Статус | Промт |
| :--- | :--- | ---: | :--- | :--- |
| `SM_QuarterPost_01` | 0.22 × 0.22 × 1.65 | 2500 | — | [SM_QuarterPost_01.md](02_Priority/SM_QuarterPost_01.md) |
| `SM_PowerPole_01` | 0.4 × 0.4 × 6.5 | 5000 | — | [SM_PowerPole_01.md](02_Priority/SM_PowerPole_01.md) |
| `SM_TrailSign_01` | 0.15 × 0.15 × 2.1 | 2500 | — | [SM_TrailSign_01.md](02_Priority/SM_TrailSign_01.md) |
| `SM_AnimalTrap_01` | 0.35 × 0.35 × 0.12 | 5000 | — | [SM_AnimalTrap_01.md](02_Priority/SM_AnimalTrap_01.md) |
| `SM_FuelCanister_01` | 0.35 × 0.18 × 0.48 | 4000 | — | [SM_FuelCanister_01.md](02_Priority/SM_FuelCanister_01.md) |
| `SM_Bonfire_01` | 0.9 × 0.9 × 0.45 | 3500 | — | [SM_Bonfire_01.md](02_Priority/SM_Bonfire_01.md) |

## Приоритет 3 — архитектура и доминанты

| Ассет | Габарит, м | Трис | Статус | Промт |
| :--- | :--- | ---: | :--- | :--- |
| `SM_RangerCabin_01` | 6 × 7.5 × 4.2 | 60000 | — | [SM_RangerCabin_01.md](03_Priority/SM_RangerCabin_01.md) |
| `SM_FireTower_01` | 7.00 × 7.00 × 22.16 | 45000 | ✅ готов | [SM_FireTower_01.md](03_Priority/SM_FireTower_01.md) |
| `SM_TractorTDT55_01` | 2.5 × 5.95 × 2.5 | 35000 | ✅ готов | [SM_TractorTDT55_01.md](03_Priority/SM_TractorTDT55_01.md) |
| `SM_WeatherStation_01` | 5 × 6 × 3.8 | 40000 | — | [SM_WeatherStation_01.md](03_Priority/SM_WeatherStation_01.md) |

## Приоритет 4 — предметы в руках

| Ассет | Габарит, м | Трис | Статус | Промт |
| :--- | :--- | ---: | :--- | :--- |
| `SM_MapClipboard_01` | 0.32 × 0.24 × 0.02 | 3000 | ✅ готов | [SM_MapClipboard_01.md](04_Priority/SM_MapClipboard_01.md) |
| `SM_WoodAxe_01` | 0.18 × 0.75 × 0.05 | 2500 | ✅ готов | [SM_WoodAxe_01.md](04_Priority/SM_WoodAxe_01.md) |
| `SM_ShotgunIZH27_01` | 0.07 × 1.15 × 0.15 | 6000 | ✅ готов | [SM_ShotgunIZH27_01.md](04_Priority/SM_ShotgunIZH27_01.md) |
| `SM_HuntingRifle_01` | 0.06 × 1.02 × 0.14 | 6000 | — | [SM_HuntingRifle_01.md](04_Priority/SM_HuntingRifle_01.md) |
| `SM_HuntingSkis_01` | 0.15 × 1.75 × 0.08 | 4000 | — | [SM_HuntingSkis_01.md](04_Priority/SM_HuntingSkis_01.md) |

## Приоритет 5 — дополнительные пропсы (внесены в Doc/05 §7)

| Ассет | Габарит, м | Трис | Статус | Промт |
| :--- | :--- | ---: | :--- | :--- |
| `SM_Shed_01` | 3 × 3.5 × 2.6 | 18000 | — | [SM_Shed_01.md](05_Extras/SM_Shed_01.md) |
| `SM_Workbench_01` | 1.8 × 0.7 × 0.9 | 5000 | — | [SM_Workbench_01.md](05_Extras/SM_Workbench_01.md) |
| `SM_Vise_01` | 0.3 × 0.22 × 0.2 | 3000 | — | [SM_Vise_01.md](05_Extras/SM_Vise_01.md) |
| `SM_GrindingWheel_01` | 0.45 × 0.3 × 0.35 | 3500 | — | [SM_GrindingWheel_01.md](05_Extras/SM_GrindingWheel_01.md) |
| `SM_DieselGenerator_01` | 0.9 × 0.55 × 0.75 | 9000 | — | [SM_DieselGenerator_01.md](05_Extras/SM_DieselGenerator_01.md) |
| `SM_BurzhuykaStove_01` | 0.45 × 0.65 × 0.6 | 5000 | — | [SM_BurzhuykaStove_01.md](05_Extras/SM_BurzhuykaStove_01.md) |
| `SM_FenceSegment_01` | 2.5 × 0.12 × 1.2 | 3500 | — | [SM_FenceSegment_01.md](05_Extras/SM_FenceSegment_01.md) |
| `SM_Gate_01` | 1.2 × 0.15 × 1.2 | 2500 | — | [SM_Gate_01.md](05_Extras/SM_Gate_01.md) |
| `SM_Bunk_01` | 2 × 0.9 × 0.55 | 4000 | — | [SM_Bunk_01.md](05_Extras/SM_Bunk_01.md) |
| `SM_Tulup_01` | 0.9 × 0.6 × 0.25 | 4000 | — | [SM_Tulup_01.md](05_Extras/SM_Tulup_01.md) |
| `SM_ClothesLine_01` | 2.2 × 0.05 × 0.35 | 1200 | — | [SM_ClothesLine_01.md](05_Extras/SM_ClothesLine_01.md) |
| `SM_Bucket_01` | 0.28 × 0.28 × 0.3 | 2500 | — | [SM_Bucket_01.md](05_Extras/SM_Bucket_01.md) |
| `SM_Pot_01` | 0.22 × 0.3 × 0.18 | 2000 | — | [SM_Pot_01.md](05_Extras/SM_Pot_01.md) |
| `SM_Labaz_01` | 3.40 × 3.85 × 4.14 | 12000 | ✅ готов | [SM_Labaz_01.md](05_Extras/SM_Labaz_01.md) |
| `SM_SledgeWagon_01` | 2.6 × 5.5 × 2.4 | 15000 | — | [SM_SledgeWagon_01.md](05_Extras/SM_SledgeWagon_01.md) |
| `SM_FuelBarrel_01` | 0.6 × 0.6 × 0.91 | 3000 | ✅ готов | [SM_FuelBarrel_01.md](05_Extras/SM_FuelBarrel_01.md) |
| `SM_LogStack_01` | 4 × 1.64 × 1.11 | 8000 | ✅ готов | [SM_LogStack_01.md](05_Extras/SM_LogStack_01.md) |
| `SM_FieldBag_01` | 0.35 × 0.18 × 0.28 | 3500 | — | [SM_FieldBag_01.md](05_Extras/SM_FieldBag_01.md) |
| `SM_KeyRing_01` | 0.1 × 0.03 × 0.14 | 1500 | — | [SM_KeyRing_01.md](05_Extras/SM_KeyRing_01.md) |
| `SM_ZenitCamera_01` | 0.15 × 0.1 × 0.1 | 4500 | — | [SM_ZenitCamera_01.md](05_Extras/SM_ZenitCamera_01.md) |
| `SM_Note_01` | 0.15 × 0.21 × 0.01 | 200 | — | [SM_Note_01.md](05_Extras/SM_Note_01.md) |
| `SM_Journal_01` | 0.2 × 0.26 × 0.04 | 1200 | ✅ готов | [SM_Journal_01.md](05_Extras/SM_Journal_01.md) |
| `SM_Dugout_01` | 5.70 × 6.15 × 3.44 | 10000 | ✅ готов | [SM_Dugout_01.md](05_Extras/SM_Dugout_01.md) |
| `SM_Flare_01` | 0.042 × 0.043 × 0.338 | 1500 | ✅ готов | [SM_Flare_01.md](05_Extras/SM_Flare_01.md) |
| `SM_Binoculars_01` | 0.20 × 0.167 × 0.097 | 3500 | ✅ готов | [SM_Binoculars_01.md](05_Extras/SM_Binoculars_01.md) |
| `SM_Anemometer_01` | 0.6 × 0.6 × 1.2 | 4000 | — | [SM_Anemometer_01.md](05_Extras/SM_Anemometer_01.md) |
| `SM_PsychroBooth_01` | 0.6 × 0.5 × 1.3 | 3000 | — | [SM_PsychroBooth_01.md](05_Extras/SM_PsychroBooth_01.md) |
| `SM_AntennaMast_01` | 1.2 × 1.2 × 15 | 12000 | — | [SM_AntennaMast_01.md](05_Extras/SM_AntennaMast_01.md) |
| `SM_Transmitter_01` | 0.6 × 0.4 × 0.45 | 7000 | — | [SM_Transmitter_01.md](05_Extras/SM_Transmitter_01.md) |
| `SM_FuseBlock_01` | 0.3 × 0.15 × 0.2 | 2500 | — | [SM_FuseBlock_01.md](05_Extras/SM_FuseBlock_01.md) |
| `SM_GunCleaningKit_01` | 0.35 × 0.08 × 0.22 | 2500 | — | [SM_GunCleaningKit_01.md](05_Extras/SM_GunCleaningKit_01.md) |
| `SM_FieldKnife_01` | 0.05 × 0.25 × 0.03 | 1500 | — | [SM_FieldKnife_01.md](05_Extras/SM_FieldKnife_01.md) |
| `SM_Flask_01` | 0.16 × 0.09 × 0.25 | 1500 | — | [SM_Flask_01.md](05_Extras/SM_Flask_01.md) |
| `SM_Thermos_01` | 0.11 × 0.11 × 0.3 | 2000 | — | [SM_Thermos_01.md](05_Extras/SM_Thermos_01.md) |
| `SM_FootWraps_01` | 0.35 × 0.3 × 0.04 | 1000 | — | [SM_FootWraps_01.md](05_Extras/SM_FootWraps_01.md) |
| `SM_SkiWax_01` | 0.06 × 0.04 × 0.03 | 800 | — | [SM_SkiWax_01.md](05_Extras/SM_SkiWax_01.md) |
| `SM_Rag_01` | 0.35 × 0.3 × 0.03 | 600 | — | [SM_Rag_01.md](05_Extras/SM_Rag_01.md) |

## Приоритет 6 — персонаж (прототип, без рига)

Прототипы для масштаба, теней и первого лица. Скелет, скиннинг и анимации — отдельный этап после тестовой сцены (`Doc/05 §8`).

| Ассет | Габарит, м | Трис | Статус | Промт |
| :--- | :--- | ---: | :--- | :--- |
| `CH_Player_Arms_FP_01` | ≈0.34 × 0.46 × 0.30 (рабочая зона) | 8000 | ✅ прототип | [CH_Player_Arms_FP_01.md](00_Character/CH_Player_Arms_FP_01.md) |
| `CH_Player_Body_01` | 0.62 × 0.36 × 1.82 | 9000 | ✅ прототип | [CH_Player_Body_01.md](00_Character/CH_Player_Body_01.md) |

## Общие требования приёмки (для всех 78 ассетов)

Эти пункты уже добавлены в чек-лист каждого промта. При создании нового промта копируйте их в `§6` (или в `§5` для короткого шаблона без «Подвижных узлов»):

- [ ] Все материалы из списка присутствуют отдельными слотами; после `join/dedupe` у каждого материала есть полигоны.
- [ ] Число материалов в FBX/GLB совпадает с ожидаемым; нет материала с нулевым числом полигонов.
- [ ] Unity: `Bake Axis Conversion` включён, модель вертикальна (высота по `Y`), у Renderer нет `<null>` материалов.
- [ ] PBR-карты (BaseColor, Normal, MetallicSmoothness, AO), если предусмотрены, назначены в URP Lit без magenta.

Автоматическая проверка: в Unity меню **`Cordon → Validate Assets`**. Общие правила моделирования — `AGENTS.md`, функция безопасного dedupe — `blender/lib/material_utils.py`.

## Порядок сборки

1. Приоритет 0 (17 плановых пропсов): сначала дровяной цикл (`SM_HandSaw_01`, `SM_Deadfall_01`, `SM_DryingRack_01`, `SM_Matches_01`), затем плакат и квестовые детали.
2. Приоритет 1 (8 пропсов) → тестовая сцена «Интерьер сторожки».
3. `StoveController.cs` + `ThermoregulationSystem.cs` + `ReadableInteraction.cs` по `Doc/04_Unity_Architecture.md`.
4. Приоритет 2 → 3 → 4, затем Приоритет 5 по локациям.
5. Приоритет 6 — персонаж: прототипы `CH_Player_Arms_FP_01`, `CH_Player_Body_01` готовы; риг и анимации — после тестовой сцены.
