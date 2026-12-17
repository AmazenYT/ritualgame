
using UnityEngine;

public class TaskShowcaseTarget : MonoBehaviour
{
    public enum TaskLocation
    {
        Indoor,
        BackGarden
    }

    [Header("Task Settings")]
    public TaskObject.TaskType taskType;

    [Header("Task Location")]
    public TaskLocation taskLocation = TaskLocation.Indoor;

    [Header("Highlight Position")]
    [SerializeField] private Transform highlightPoint;

    public Vector3 GetHighlightPosition()
    {
        return highlightPoint != null
            ? highlightPoint.position
            : transform.position;
    }
}
