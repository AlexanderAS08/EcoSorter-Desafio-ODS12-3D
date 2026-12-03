# EcoSorter 3D — Desafío ODS 12

Videojuego 3D hecho en **Unity 6** sobre el **ODS 12: Producción y consumo responsables**.
El jugador es el encargado de reciclaje del parque: la basura llega por una cinta transportadora
y debe arrastrarla al tacho correcto (Plástico, Orgánicos, Metales o No aprovechables) antes de que se escape.

## Cómo se juega
- Arrastra y suelta cada residuo en su tacho (mouse o pantalla táctil).
- Acierto: +10 puntos. Error: −1 vida (hay 3).
- Bombas: no se tocan. Objetos dorados: +30 puntos.
- Esc: pausa.

## Niveles
| Nivel | Ambiente | Meta | Novedades |
|---|---|---|---|
| 1 | Día en el parque | 100 puntos | Mecánica base y NPC |
| 2 | Atardecer, modo difícil | 300 puntos | Más velocidad, bombas y objetos dorados |

## Aspectos técnicos
- **Patrones:** Singleton (`GameManager`, `AudioManager`, `EffectsManager`), Observer (`GameEvents`) y Object Pool (`ObjectPool<T>`).
- **IA:** NPC “vecino descuidado” con máquina de estados (Esperar, Caminar, Lanzar, Asustado, Celebrar).
- **Física:** Rigidbody, triggers, colisiones, tiro parabólico y `AddExplosionForce`.
- **Datos:** niveles y residuos configurables con ScriptableObjects (`LevelConfig`, `TrashData`).
- **Arte y audio:** pixel art y sonidos generados por código (Python).
- **Plataforma:** WebGL, publicado en Unity Play.

## Cómo abrir el proyecto
1. Abrir la carpeta con Unity 6 (6000.3.x).
2. Instalar TMP Essentials si Unity lo pide.
3. Menú **EcoSorter 3D → Construir juego** y luego abrir la escena `Main3D`.

## Estructura
```
Assets/EcoSorter3D/
├── Scripts/   código C#
├── Editor/    builder que genera escena, prefabs y materiales
├── Data/      ScriptableObjects de niveles y residuos
├── Sprites/   pixel art (residuos, tachos, UI, efectos)
├── Audio/     música y efectos de sonido
└── Fonts/     Pixelify Sans
```

## Equipo
Universidad Continental — Ingeniería de Sistemas e Informática.
