using UnityEngine;

/// <summary>The sign at the range that shows the score.</summary>
public class ScoreSign : MonoBehaviour { void Awake() => Breakable.board = GetComponent<Sign>(); }
