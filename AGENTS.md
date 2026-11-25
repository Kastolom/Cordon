## Правила моделирования для Unity (Fast Mode)
- **Один ассет за раз (СТРОГО):** Генерируй строго ОДНУ целевую модель за один запрос. Если пользователь просит несколько моделей сразу, генерируй их по очереди отдельными вызовами с полной очисткой сцены перед каждой.
- **Автоочистка сцены перед стартом (ОБЯЗАТЕЛЬНО):** Каждый скрипт генерации ОБЯЗАН начинаться с полной безопасной очистки сцены от предыдущих объектов, мешей, материалов и текстур (НИКОГДА не используй `bpy.ops.wm.read_factory_settings()`, так как это обрывает соединение MCP):
  ```python
  import bpy
  for obj in list(bpy.data.objects):
      bpy.data.objects.remove(obj, do_unlink=True)
  for block in (bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights, bpy.data.images, bpy.data.curves):
      for item in list(block):
          block.remove(item)
  ```
- **Скорость и выполнение:** Выполняй задачу строго за ОДИН вызов инструмента `execute_blender_code`. НЕ вызывай `get_scene_info`, НЕ делай скриншоты вьюпорта и НЕ разбивай код на несколько шагов. Сразу пиши полный скрипт и после выполнения отвечай «Готово» со списком созданных материалов.
- **Сцена (ВАЖНО):** НИКОГДА не используй `bpy.ops.wm.read_factory_settings()` — это обрывает соединение с MCP-сервером! Очищай сцену только удалением объектов и неиспользуемых дата-блоков:
  `for obj in list(bpy.data.objects): bpy.data.objects.remove(obj, do_unlink=True)`
  `for block in (bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights):`
  `    for item in list(block): block.remove(item)`
- **Масштаб и трансформации:** 1 единица = 1 метр. Применяй Location, Rotation и Scale (`bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)`) перед завершением.
- **Ориентация и Origin:** Лицевая сторона объекта смотрит по оси `-Y`, точка опоры (Origin) находится строго в основании объекта по центру `(0, 0, 0)`.
- **Материалы:** Используй ТОЛЬКО узел `Principled BSDF` без сложных процедурных связок (Noise/ColorRamp и т.д.). Используй простые PBR-значения или текстуры (Base Color, Roughness, Metallic, Normal Map), совместимые с экспортом в FBX/glTF.
- **Сетка и UV:** Следи за нормалями (`normals_make_consistent`), избегай N-гонов и внутренних пересекающихся полигонов, включай сглаживание по углам. Всегда делай UV-развертку (`bpy.ops.uv.smart_project()`).

## Автоматическое сохранение и экспорт (ОБЯЗАТЕЛЬНО В КОНЦЕ КАЖДОГО СКРИПТА)
После создания и финализации модели в том же вызове `execute_blender_code` выполни сохранение исходников и экспорт для Unity (используя имя главного ассета `<AssetName>`, например `SM_RangerStove_01`):

1. **Сохранение Python-скрипта:** Сохраняй написанный скрипт генерации в файл `blender/<AssetName>.py`.
2. **Упаковка текстур и сохранение `.blend`:**
   ```python
   import os, bpy
   os.makedirs("blender", exist_ok=True)
   os.makedirs("Models/fbx", exist_ok=True)
   os.makedirs("Models/glb", exist_ok=True)
   try:
       bpy.ops.file.pack_all()
   except Exception:
       pass
   bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(f"blender/{asset_name}.blend"))
   ```
3. **Экспорт в FBX (с настройками под Unity):**
   ```python
   bpy.ops.export_scene.fbx(
       filepath=os.path.abspath(f"Models/fbx/{asset_name}.fbx"),
       use_selection=False,
       apply_scale_options='FBX_SCALE_UNITS',
       axis_forward='-Z',
       axis_up='Y',
       path_mode='COPY',
       embed_textures=True
   )
   ```
4. **Экспорт в glTF Binary (`.glb`):**
   ```python
   bpy.ops.export_scene.gltf(
       filepath=os.path.abspath(f"Models/glb/{asset_name}.glb"),
       export_format='GLB',
       use_selection=False,
       export_apply=True
   )
   ```