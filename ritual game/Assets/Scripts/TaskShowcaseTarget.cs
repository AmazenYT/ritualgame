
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
}
