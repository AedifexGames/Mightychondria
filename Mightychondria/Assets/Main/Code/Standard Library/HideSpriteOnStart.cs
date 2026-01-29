using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public class HideSpriteOnStart : MonoBehaviour
{
    public bool invert;
    public bool image = false;
    // Start is called before the first frame update
    private void Awake()
    {
        if (!image)
        {
            if (invert)
                GetComponent<SpriteRenderer>().enabled = true;
            else
                GetComponent<SpriteRenderer>().enabled = false;
        }
        else
        {
            if (invert)
                GetComponent<Image>().enabled = true;
            else
                GetComponent<Image>().enabled = false;
        }
    }

}
