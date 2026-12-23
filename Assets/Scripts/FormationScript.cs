using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;

public class FormationScript : MonoBehaviour {

	public float speed;
	public float min;
	public float max;
    bool movedown = false;
    public int count;
    public float UFOPerSeconds;
    public float speedUp;
    public GameObject UFOPrefab1;
    public GameObject UFOPrefab2;
    float elapsedTime = 0f;
    int stepSoundCount = 0;
    public float stepSoundSpeed;
    public float stepDownAmount;
    public AudioClip StepSound0;
    public AudioClip StepSound1;
    public AudioClip StepSound2;
    public AudioClip StepSound3;
    float startNewLevelTime = 0;
    public float startNewLevelDelayTime;

    public bool alienFormationMeshUpdateTrigger1 = false;
    public bool alienFormationMeshUpdateTrigger2 = false;

    //combine meshes of alien formation
    public Mesh alienFormationMesh1 = null;
    public Mesh alienFormationMesh2 = null;

    bool whichisactive = true;
    int lastAnimationParity = 0;
    Rigidbody rb;
    AudioSource audioSource;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        audioSource = GetComponent<AudioSource>();
        UFOController.count = 0;
    }

    void OnDestroy()
    {
        if (alienFormationMesh1 != null) Destroy(alienFormationMesh1);
        if (alienFormationMesh2 != null) Destroy(alienFormationMesh2);
    }

    public void ToggleRight()
    {
        speed = -Mathf.Abs(speed);
        rb.velocity = new Vector3(speed, 0, 0);
        movedown = true;
    }

    public void ToggleLeft()
    {
        speed = Mathf.Abs(speed);
        rb.velocity = new Vector3(speed, 0, 0);
        movedown = true;
    }

    public void SpeedUp()
    {
        count--;

        if (count == 0)
        {
            startNewLevelTime = Time.time;
        }

        if (speed > 0)
        {
            speed = speed + speedUp;
        }
        else
        {
            speed = speed - speedUp;
        }
        rb.velocity = new Vector3(speed, 0, 0);
    }

    void MoveDownCheck()
    {
        if (transform.position.x > max)
        {
            speed = -Mathf.Abs(speed);
            rb.velocity = new Vector3(speed, 0, 0);
            movedown = true;
        }
        else if (transform.position.x < min)
        {
            speed = Mathf.Abs(speed);
            rb.velocity = new Vector3(speed, 0, 0);
            movedown = true;
        }

        if (movedown)
        {
            movedown = false;
            rb.MovePosition(new Vector3(
                    transform.position.x,
                    transform.position.y - stepDownAmount,
                    transform.position.z));
        }
    }

    void NewSceneCheck(float time)
    {

        if ((startNewLevelTime != 0) && (time > startNewLevelTime + startNewLevelDelayTime))
        {
            if (SceneManager.GetActiveScene().buildIndex < SceneManager.sceneCountInBuildSettings - 1)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
            }
            else
            {
                SceneManager.LoadScene(0);
            }
        }
    }

    void StepSoundCheck(float deltaTime)
    {
        elapsedTime += deltaTime;

        if ((elapsedTime * Mathf.Abs(speed) > stepSoundSpeed) && (count != 0))
        {
            switch (stepSoundCount)
            {
                case 0:
                    audioSource.PlayOneShot(StepSound0);
                    break;
                case 1:
                    audioSource.PlayOneShot(StepSound1);
                    break;
                case 2:
                    audioSource.PlayOneShot(StepSound2);
                    break;
                case 3:
                    audioSource.PlayOneShot(StepSound3);
                    break;
                default:
                    stepSoundCount = 0;
                    break;
            }
            stepSoundCount++;
            if (stepSoundCount > 3)
            {
                stepSoundCount = 0;
            }
            elapsedTime = 0;
        }
    }

    void UFOCheck(float deltaTime)
    {
        float probability = UFOPerSeconds * deltaTime;
        if (Random.value < probability)
        {
            if (UFOController.count == 0)
            {
                if (Random.value < 0.5)
                {
                    GameObject UFO = Instantiate(UFOPrefab1, Vector3.zero, Quaternion.identity) as GameObject;
                }
                else
                {
                    GameObject UFO = Instantiate(UFOPrefab2, Vector3.zero, Quaternion.identity) as GameObject;
                }
            }
        }
    }

    void EnableChildRenderers()
    {
        MeshRenderer parentRenderer = GetComponent<MeshRenderer>();
        if (parentRenderer != null)
        {
            parentRenderer.enabled = false;
        }

        foreach (Transform child in transform)
        {
            foreach (Transform grandchild in child)
            {
                MeshRenderer mr = grandchild.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.enabled = true;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                }
            }
        }
    }

    void FlipAnimationFrame()
    {
        foreach (Transform child in transform)
        {
            foreach (Transform grandchild in child)
            {
                grandchild.gameObject.SetActive(!grandchild.gameObject.activeSelf);
            }
        }
        whichisactive = !whichisactive;
    }

    void MeshCheck()
    {
        int parity = stepSoundCount % 2;
        if (parity != lastAnimationParity)
        {
            lastAnimationParity = parity;
            FlipAnimationFrame();
        }
    }

    void FixedUpdate () {

        MoveDownCheck();

        //NewSceneCheck(Time.fixedTime);

        //StepSoundCheck(Time.fixedDeltaTime);

        //UFOCheck(Time.fixedDeltaTime);

        //MeshCheck();
   }

    void Update()
    {
        //MoveDownCheck();

        NewSceneCheck(Time.time);

        StepSoundCheck(Time.deltaTime);

        UFOCheck(Time.deltaTime);

        MeshCheck();
    }

    public void UpdateMesh1()
    {    
        // save current position so we can set it to zero so the localToWorldMatrix works correctly
        Vector3 position = transform.position;
        transform.position = Vector3.zero;

        if (whichisactive != false)
        {
            // flip the meshes
            foreach (Transform child in transform)
            {
                foreach (Transform grandchild in child.transform)
                {
                    grandchild.gameObject.SetActive(!grandchild.gameObject.activeSelf);
                }
            }
            whichisactive = false;
        }

        // gather the formation meshes together and make a single mesh to draw
        MeshFilter[] meshFilters1 = GetComponentsInChildren<MeshFilter>(); // this only returns the active meshes
        System.Collections.Generic.List<CombineInstance> combine1 = new System.Collections.Generic.List<CombineInstance>(meshFilters1.Length);

        for (int i = 1; i < meshFilters1.Length; i++) // skip first mesh as it is our own
        {
            if (meshFilters1[i].sharedMesh == null) continue;
            combine1.Add(new CombineInstance
            {
                mesh = meshFilters1[i].sharedMesh,
                transform = meshFilters1[i].transform.localToWorldMatrix
            });
        }

        // clear the current one if needed
        if (alienFormationMesh1 != null)
        {
            alienFormationMesh1.Clear();
        }
        else
        {
            alienFormationMesh1 = new Mesh();
        }

        alienFormationMesh1.CombineMeshes(combine1.ToArray());

        //restore position
        transform.position = position;

        alienFormationMeshUpdateTrigger1 = false;
    }

    public void UpdateMesh2()
    {
        // save current position so we can set it to zero so the localToWorldMatrix works correctly
        Vector3 position = transform.position;
        transform.position = Vector3.zero;

        if (whichisactive != true)
        {
            // flip the meshes
            foreach (Transform child in transform)
            {
                foreach (Transform grandchild in child.transform)
                {
                    grandchild.gameObject.SetActive(!grandchild.gameObject.activeSelf);
                }
            }
            whichisactive = true;
        }

        // gather the formation meshes together and make a single mesh to draw
        MeshFilter[] meshFilters2 = GetComponentsInChildren<MeshFilter>(); // this only returns the active meshes
        System.Collections.Generic.List<CombineInstance> combine2 = new System.Collections.Generic.List<CombineInstance>(meshFilters2.Length);

        for (int i = 1; i < meshFilters2.Length; i++) // skip first mesh as it is our own
        {
            if (meshFilters2[i].sharedMesh == null) continue;
            combine2.Add(new CombineInstance
            {
                mesh = meshFilters2[i].sharedMesh,
                transform = meshFilters2[i].transform.localToWorldMatrix
            });
        }

        // clear the current one if needed
        if (alienFormationMesh2 != null)
        {
            alienFormationMesh2.Clear();
        }
        else
        {
            alienFormationMesh2 = new Mesh();
        }

        alienFormationMesh2.CombineMeshes(combine2.ToArray());

        //restore position
        transform.position = position;
        alienFormationMeshUpdateTrigger2 = false;
    }

    void Start()
    {
        // start the formation moving
        rb.velocity = new Vector3(speed, 0, 0);

        // Render individual alien meshes directly instead of rebuilding combined meshes on every kill
        EnableChildRenderers();
        lastAnimationParity = stepSoundCount % 2;
    }
}
