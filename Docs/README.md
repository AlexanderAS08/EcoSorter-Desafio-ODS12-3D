# Documentación — EcoSorter 3D

## Capturas del juego

| Nivel 1 · Día en el parque | Nivel 2 · Atardecer |
|---|---|
| ![Nivel 1](captura_nivel1.jpg) | ![Nivel 2](captura_nivel2.jpg) |

| Bombas | Objeto dorado |
|---|---|
| ![Bomba](captura_nivel2_bomba.jpg) | ![Dorado](captura_nivel2_dorado.jpg) |

## Optimización y Profiler

- **Object Pool:** los textos flotantes y las partículas se reutilizan en vez de crearse y destruirse, lo que evita picos del GarbageCollector.
- **Listas estáticas:** los tachos se registran en una lista al activarse, en lugar de buscarlos con `FindObjectsOfType` en cada frame.
- **Eventos (Observer):** la UI, el NPC, las luces y el parque reaccionan a eventos y no consultan el estado en cada `Update`.
- **Captura del Profiler:** `profiler.png` (CPU Usage en Play Mode).

## Enlaces
- Juego en Unity Play: *(pegar link)*
- GDD: *(pegar link)*
