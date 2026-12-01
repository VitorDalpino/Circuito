using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(InterlagosTrack))]
public class InterlagosTrackEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var track = (InterlagosTrack)target;
        EditorGUILayout.HelpBox("Waypoints control a closed, smooth B-spline. Stop Play, edit points, then Rebuild. Length: "
            + track.CircuitLength.ToString("0.0") + " m. Width: " + track.Width.ToString("0.0") + " m.", MessageType.Info);
        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            if (GUILayout.Button("Normalize length to 861.8 m (1:5)"))
            { Undo.RecordObject(track, "Normalize circuit"); track.NormalizeLength(); EditorUtility.SetDirty(track); }
            if (GUILayout.Button("Rebuild track"))
            { track.Rebuild(); EditorSceneManagerSave(track); }
        }
    }
    static void EditorSceneManagerSave(InterlagosTrack track)
    { UnityEditor.SceneManagement.EditorSceneManager.SaveScene(track.gameObject.scene); }
    void OnSceneGUI()
    {
        var track = (InterlagosTrack)target;
        if (Application.isPlaying) return;
        for (int i = 0; i < track.waypoints.Count; i++)
        {
            var point = track.waypoints[i];
            Vector3 world = track.transform.TransformPoint(point.position);
            Handles.Label(world + Vector3.up, i + ": " + point.section);
            EditorGUI.BeginChangeCheck();
            Vector3 moved = Handles.PositionHandle(world, track.transform.rotation);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(track, "Move circuit waypoint");
                point.position = track.transform.InverseTransformPoint(moved);
                track.waypoints[i] = point; EditorUtility.SetDirty(track);
            }
        }
    }
}
