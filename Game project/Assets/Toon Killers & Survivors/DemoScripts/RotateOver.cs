using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RotateOver : MonoBehaviour {

	void Awake () {
		if (SceneManager.GetActiveScene().name != "Demo") {
			enabled = false;
		}
	}

	// Use this for initialization
	void Start () {
		if (SceneManager.GetActiveScene().name != "Demo") {
			enabled = false;
		}
	}

    public float speed = 1f;
	// Update is called once per frame
	void Update () {
        if (SceneManager.GetActiveScene().name != "Demo") {
            enabled = false;
            return;
        }
        transform.Rotate(new Vector3(0, speed, 0));
	}
}
