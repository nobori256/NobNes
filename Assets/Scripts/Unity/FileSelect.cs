using UnityEngine;
using System.Collections;

public class FileSelect : MonoBehaviour {

    private static FileSelect _instance;
    public static FileSelect instance
    {
        get
        {
            return _instance;
        }
    }

    public delegate void OnFileNameSelectDelegate(string str);
    public OnFileNameSelectDelegate onFileNameSelectDelegate
    {
        get;
        set;
    }

    void Awake()
    {
        _instance = this;
    }

    public void OnFileNameSelect(string str)
    {
        Debug.Log(str);
        if (onFileNameSelectDelegate != null)
            onFileNameSelectDelegate(str);
    }
}
