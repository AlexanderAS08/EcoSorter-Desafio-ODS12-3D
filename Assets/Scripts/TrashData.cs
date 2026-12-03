using UnityEngine;

namespace EcoSorter3D
{
    /// <summary>
    /// Datos de un objeto que aparece en la cinta (residuo o bomba). Es un ScriptableObject:
    /// los datos viven en archivos editables en el Inspector, separados de la lógica.
    /// Crea más desde Assets > Create > EcoSorter 3D > Trash Data.
    /// </summary>
    [CreateAssetMenu(fileName = "NuevoResiduo", menuName = "EcoSorter 3D/Trash Data")]
    public class TrashData : ScriptableObject
    {
        [Tooltip("Nombre del objeto en español (por ejemplo, 'Botella PET').")]
        public string itemName = "Residuo";

        [Tooltip("Tacho al que pertenece este objeto.")]
        public TrashType type = TrashType.Plastico;

        [Tooltip("Sprite pixel art del objeto.")]
        public Sprite sprite;

        [Tooltip("Sprite alternativo opcional (la bomba lo usa para parpadear en rojo).")]
        public Sprite altSprite;

        [Tooltip("Puntos al clasificarlo bien (los objetos dorados usan los puntos del LevelConfig).")]
        public int points = 10;

        [Tooltip("Marca este dato como bomba: no se arrastra ni se clasifica.")]
        public bool isBomb = false;
    }
}
