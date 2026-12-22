using UnityEngine;
using UnityEngine.UI;

public class PlayerTracker : MonoBehaviour
{
    public RawImage OnScreenSprite;
    public Canvas screenCanvas;
    public Text debugText;
    public static GameObject trackingObject;
    public float xoffset;
    public float yoffset;

    private Camera mainCam;
    private RectTransform canvasRect;

    public static void SetTrackingObject(GameObject track)
    {
        trackingObject = track;
    }

    void Start()
    {
        mainCam = Camera.main;
        GetComponent<Canvas>().worldCamera = mainCam;
        canvasRect = screenCanvas.GetComponent<RectTransform>();
        OnScreenSprite.enabled = false;
        debugText.enabled = false;
        debugText.text = "";
    }

    void Update()
    {
        if (trackingObject != null && mainCam != null)
        {
            Vector3 screenMiddle = new Vector3(Screen.width / 2f, Screen.height / 2f, 0f);
            Vector3 screenpos = mainCam.WorldToScreenPoint(trackingObject.transform.position);

            float tarAngle = (Mathf.Atan2(screenpos.x - screenMiddle.x, Screen.height - screenpos.y - screenMiddle.y) * Mathf.Rad2Deg) + 90f;
            if (tarAngle < 0f)
            {
                tarAngle += 360f;
            }

            if (screenpos.z < 0f)
            {
                OnScreenSprite.enabled = true;
                OnScreenSprite.material.SetFloat("_Alpha", 0.5f);
                screenpos = new Vector3(Screen.width / 2f, Screen.height / 2f, screenpos.z);
                tarAngle -= 180f;
            }
            else
            {
                OnScreenSprite.enabled = false;
            }

            screenpos.x = Screen.width * xoffset;
            screenpos.y = Screen.height * yoffset;

            RectTransformUtility.ScreenPointToWorldPointInRectangle(canvasRect, screenpos, mainCam, out screenpos);

            OnScreenSprite.rectTransform.position = screenpos;
            OnScreenSprite.transform.rotation = mainCam.transform.rotation * Quaternion.Euler(0, 0, tarAngle);
        }
        else
        {
            OnScreenSprite.enabled = false;
        }
    }
}