using UnityEngine;

/// <summary>
/// Tek bir blok şeklinin adını, rengini ve göreceli hücre koordinatlarını
/// saklayan ScriptableObject veri varlığı.
/// </summary>
[CreateAssetMenu(fileName = "NewBlockShape", menuName = "BoomLock/Blok Şekli", order = 1)]
public class BlockShapeData : ScriptableObject
{
    [Header("Blok Bilgileri")]
    [SerializeField] private string blockName = "Tekli Blok";

    [SerializeField] private Color blockColor = new Color(0.24f, 0.65f, 0.98f, 1f);

    [Header("Hücre Koordinatları (Göreceli)")]
    [Tooltip("Bloğu oluşturan karelerin (0,0) noktasına göre konumları. Örn: 2x2 kare için (0,0), (1,0), (0,1), (1,1).")]
    [SerializeField] private Vector2Int[] cellOffsets = new Vector2Int[]
    {
        Vector2Int.zero
    };

    public string BlockName => blockName;
    public Color BlockColor => blockColor;
    public Vector2Int[] CellOffsets => cellOffsets;

    /// <summary>
    /// Bloğun slotta ve sürükleme sırasında görsel olarak tam ortalanması için
    /// kare koordinatlarının geometrik merkezini döndürür.
    /// </summary>
    public Vector2 GetVisualCenterOffset()
    {
        if (cellOffsets == null || cellOffsets.Length == 0)
        {
            return Vector2.zero;
        }

        int minX = cellOffsets[0].x;
        int maxX = cellOffsets[0].x;
        int minY = cellOffsets[0].y;
        int maxY = cellOffsets[0].y;

        for (int i = 1; i < cellOffsets.Length; i++)
        {
            Vector2Int offset = cellOffsets[i];
            if (offset.x < minX) minX = offset.x;
            if (offset.x > maxX) maxX = offset.x;
            if (offset.y < minY) minY = offset.y;
            if (offset.y > maxY) maxY = offset.y;
        }

        return new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
    }
}
