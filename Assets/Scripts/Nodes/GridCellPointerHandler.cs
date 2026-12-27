using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Her bir grid hücresine çalışma anında eklenerek fare ve dokunmatik
/// tıklama/sürükleme olaylarını BridgePuzzleManager'a ileten yardımcı bileşen.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class GridCellPointerHandler : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private Vector2Int gridPosition;
    private BridgePuzzleManager puzzleManager;
    private bool isDraggingCell;

    /// <summary>
    /// Hücre koordinatını ve bağlı olduğu BridgePuzzleManager referansını tanımlar.
    /// </summary>
    public void Initialize(Vector2Int position, BridgePuzzleManager manager)
    {
        gridPosition = position;
        puzzleManager = manager;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.dragging || puzzleManager == null)
        {
            return;
        }

        puzzleManager.HandleCellClicked(gridPosition);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (puzzleManager == null)
        {
            return;
        }

        isDraggingCell = puzzleManager.HandleCellDragBegin(gridPosition);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDraggingCell || puzzleManager == null)
        {
            return;
        }

        puzzleManager.HandleCellDrag(eventData.position);
    }

    private void OnDisable()
    {
        if (isDraggingCell)
        {
            isDraggingCell = false;
            if (puzzleManager != null)
            {
                puzzleManager.CancelActiveDrag();
            }
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDraggingCell || puzzleManager == null)
        {
            return;
        }

        isDraggingCell = false;
        puzzleManager.HandleCellDragEnd(gridPosition, eventData.pressPosition, eventData.position);
    }
}
