
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TaskShowcaseController : MonoBehaviour
{
    [Header("Cameras")]
    [SerializeField] private Camera indoorShowcaseCamera;
    [SerializeField] private Camera gardenShowcaseCamera;
    [SerializeField] private Camera gameplayCamera;

    [Header("Task System")]
    [SerializeField] private TaskRandomiser taskRandomiser;
    [SerializeField] private TaskShowcaseTarget[] taskTargets;

    [Header("Highlight Effect")]
    [SerializeField] private GameObject highlightEffectPrefab;
    [SerializeField] private Vector3 highlightOffset = Vector3.zero;

    [Header("Timing")]
    [SerializeField, Min(0.1f)]
    private float highlightDuration = 1.5f;

    [SerializeField, Min(0f)]
    private float endingDelay = 0.5f;

    [SerializeField, Min(0f)]
    private float gapBetweenHighlights = 0.3f;

    [Header("Player Controls")]
    [SerializeField] private Behaviour[] movementScripts;
    [SerializeField] private Behaviour[] interactionScripts;

    private bool[] movementWasEnabled;
    private bool[] interactionWasEnabled;

    private GameObject highlightEffectInstance;
    private ParticleSystem[] highlightParticleSystems;


    private void Start()
    {
        StartCoroutine(BeginShowcase());
    }


    private IEnumerator BeginShowcase()
    {
        // Allow TaskRandomiser.Start() to load the saved sequence.
        yield return null;

        if (taskRandomiser == null)
        {
            taskRandomiser =
                FindAnyObjectByType<TaskRandomiser>();
        }

        if (taskRandomiser == null)
        {
            Debug.LogError(
                "SHOWCASE: TaskRandomiser not found.");
            yield break;
        }

        if (indoorShowcaseCamera == null ||
            gardenShowcaseCamera == null ||
            gameplayCamera == null)
        {
            Debug.LogError(
                "SHOWCASE: Assign all three cameras.");
            yield break;
        }

        if (highlightEffectPrefab == null)
        {
            Debug.LogError(
                "SHOWCASE: Highlight effect prefab is missing.");
            yield break;
        }

        // Save and disable player controls.
        SaveAndDisableScripts(
            movementScripts,
            ref movementWasEnabled);

        SaveAndDisableScripts(
            interactionScripts,
            ref interactionWasEnabled);

        // Start with the gameplay camera active.
        indoorShowcaseCamera.enabled = false;
        gardenShowcaseCamera.enabled = false;
        gameplayCamera.enabled = true;

        List<TaskObject.TaskType> tasks =
            taskRandomiser.GetDailyTasks();

        if (tasks == null || tasks.Count == 0)
        {
            Debug.LogWarning(
                "SHOWCASE: No daily tasks were returned.");

            FinishShowcase();
            yield break;
        }

        // Separate tasks according to their assigned locations.
        List<TaskShowcaseTarget> indoorTasks =
            new List<TaskShowcaseTarget>();

        List<TaskShowcaseTarget> gardenTasks =
            new List<TaskShowcaseTarget>();

        foreach (TaskObject.TaskType task in tasks)
        {
            TaskShowcaseTarget target = FindTarget(task);

            if (target == null)
            {
                Debug.LogWarning(
                    "SHOWCASE: No target assigned for task: "
                    + task);

                continue;
            }

            if (target.taskLocation ==
                TaskShowcaseTarget.TaskLocation.Indoor)
            {
                indoorTasks.Add(target);
            }
            else
            {
                gardenTasks.Add(target);
            }
        }

        Debug.Log(
            "SHOWCASE: Total tasks: " + tasks.Count +
            " | Indoor: " + indoorTasks.Count +
            " | Garden: " + gardenTasks.Count);

        // Display all indoor tasks first.
        if (indoorTasks.Count > 0)
        {
            yield return StartCoroutine(
                ShowTaskGroup(
                    indoorTasks,
                    indoorShowcaseCamera,
                    "Indoor"
                )
            );
        }

        // Display all garden tasks afterwards.
        if (gardenTasks.Count > 0)
        {
            yield return StartCoroutine(
                ShowTaskGroup(
                    gardenTasks,
                    gardenShowcaseCamera,
                    "Back Garden"
                )
            );
        }

        yield return new WaitForSecondsRealtime(
            endingDelay);

        FinishShowcase();
    }


    private IEnumerator ShowTaskGroup(
        List<TaskShowcaseTarget> targets,
        Camera showcaseCamera,
        string locationName)
    {
        Debug.Log(
            "SHOWCASE: Starting " + locationName +
            " showcase. Tasks: " + targets.Count);

        // Activate the camera for this group.
        SwitchShowcaseCamera(showcaseCamera);

        foreach (TaskShowcaseTarget target in targets)
        {
            if (target == null)
                continue;

            // Calculate the particle spawn position.
            Vector3 position =
    target.GetHighlightPosition() + highlightOffset;

            // Diagnostic information about the target.
            Debug.Log(
                "SHOWCASE TARGET DIAGNOSTICS:\n" +
                "Task: " + target.taskType + "\n" +
                "Target Object: " + target.gameObject.name + "\n" +
                "Parent Object: " +
                (target.transform.parent != null
                    ? target.transform.parent.name
                    : "No Parent") + "\n" +
                "Local Position: " +
                target.transform.localPosition + "\n" +
                "World Position: " +
                target.transform.position + "\n" +
                "Highlight Offset: " + highlightOffset + "\n" +
                "Final Particle Position: " + position
            );

            PlayHighlightAt(position);

            Debug.Log(
                "SHOWCASE: Highlighting " +
                target.taskType + " | " + locationName);

            yield return new WaitForSecondsRealtime(
                highlightDuration);

            StopHighlight();

            if (gapBetweenHighlights > 0f)
            {
                yield return new WaitForSecondsRealtime(
                    gapBetweenHighlights);
            }
        }
    }


    private TaskShowcaseTarget FindTarget(
        TaskObject.TaskType task)
    {
        if (taskTargets == null)
            return null;

        foreach (TaskShowcaseTarget target in taskTargets)
        {
            if (target != null &&
                target.taskType == task)
            {
                Debug.Log(
                    "SHOWCASE TARGET FOUND: " +
                    target.gameObject.name +
                    " | Position: " +
                    target.transform.position
                );

                return target;
            }
        }

        return null;
    }


    private void SwitchShowcaseCamera(Camera selectedCamera)
    {
        indoorShowcaseCamera.enabled = false;
        gardenShowcaseCamera.enabled = false;
        gameplayCamera.enabled = false;

        selectedCamera.enabled = true;

        Debug.Log(
            "SHOWCASE: Camera switched to " +
            selectedCamera.name);
    }


    private void PlayHighlightAt(Vector3 position)
    {
        StopHighlight();

        if (highlightEffectPrefab == null)
        {
            Debug.LogError(
                "SHOWCASE: Highlight effect prefab is missing.");
            return;
        }

        // Instantiate a fresh effect for every highlight.
        highlightEffectInstance = Instantiate(
            highlightEffectPrefab,
            position,
            Quaternion.identity
        );

        highlightParticleSystems =
            highlightEffectInstance
                .GetComponentsInChildren<ParticleSystem>(true);

        Debug.Log(
            "SHOWCASE: Instantiated effect at " + position +
            ". Particle systems found: " +
            highlightParticleSystems.Length);

        if (highlightParticleSystems.Length == 0)
        {
            Debug.LogError(
                "SHOWCASE: No Particle Systems found on " +
                "the prefab or its children.");
            return;
        }

        highlightEffectInstance.SetActive(true);

        foreach (ParticleSystem ps in highlightParticleSystems)
        {
            if (ps == null)
                continue;

            ps.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );

            ps.Clear(true);
            ps.Play(true);

            Debug.Log(
                "SHOWCASE: Playing '" + ps.name +
                "', isPlaying = " + ps.isPlaying);
        }
    }


    private void StopHighlight()
    {
        if (highlightEffectInstance == null)
            return;

        Destroy(highlightEffectInstance);

        highlightEffectInstance = null;
        highlightParticleSystems = null;
    }


    private void FinishShowcase()
    {
        StopHighlight();

        // Disable both showcase cameras.
        if (indoorShowcaseCamera != null)
            indoorShowcaseCamera.enabled = false;

        if (gardenShowcaseCamera != null)
            gardenShowcaseCamera.enabled = false;

        // Restore the gameplay camera.
        if (gameplayCamera != null)
            gameplayCamera.enabled = true;

        // Restore player controls.
        RestoreScripts(
            movementScripts,
            movementWasEnabled);

        RestoreScripts(
            interactionScripts,
            interactionWasEnabled);

        Debug.Log(
            "SHOWCASE: Complete. Player control restored.");
    }


    private void SaveAndDisableScripts(
        Behaviour[] scripts,
        ref bool[] previousStates)
    {
        if (scripts == null)
            return;

        previousStates = new bool[scripts.Length];

        for (int i = 0; i < scripts.Length; i++)
        {
            if (scripts[i] == null)
                continue;

            previousStates[i] = scripts[i].enabled;
            scripts[i].enabled = false;
        }
    }


    private void RestoreScripts(
        Behaviour[] scripts,
        bool[] previousStates)
    {
        if (scripts == null || previousStates == null)
            return;

        for (int i = 0; i < scripts.Length; i++)
        {
            if (scripts[i] != null)
            {
                scripts[i].enabled = previousStates[i];
            }
        }
    }
}
