using UnityEngine;
using goe.framework.resource;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class FileNameBar : MonoBehaviour
    , IBeginDragHandler
    , IDragHandler
    , IEndDragHandler
{
    [SerializeField]
	private Text m_Text = null;
	[SerializeField]
	private string m_PreLoadFile = "spr_sample00.nes";

	private bool m_IsPreLoaded = false; // フラグを追加

    private string m_Id = "";
    public string id
    {
        get { return m_Id; }
    }
    private ScrollWindow m_ScrollWindow = null;
    private Vector2 m_WorldPos = Vector2.zero;

    private Vector2 m_BeginPos = Vector2.zero;
    private Vector2 m_OffsetPos = Vector2.zero;

    public static FileNameBar Load(GameObject parent)
	{
		var obj = ResourceManager.Instanciate(goe.nes.setting.NesDefine.PrefabDir + "FileNameBar", parent);
		obj.SetActive(true);
		return obj.GetComponent<FileNameBar>();
	}

    public void Setup(ScrollWindow scrollWindow, Vector2 worldPos, string id, string fileName)
    {
        m_ScrollWindow = scrollWindow;
        m_WorldPos = worldPos;
        m_Id = id;
        m_Text.text = fileName;

		if (!m_IsPreLoaded && !string.IsNullOrEmpty(m_PreLoadFile))
    	{
    	    m_IsPreLoaded = true; // 実行済みにする
        	MainCtrl.instance.RomLoad(m_PreLoadFile);
    	}
        Update();
    }

    void Update()
    {
        if (!m_ScrollWindow.AreaCheck(m_WorldPos))
        {
            this.gameObject.SetActive(false);
            Destroy(this.gameObject);
            return;
        }
        var pos = m_ScrollWindow.windowSize;
        pos.x = 0;
        transform.localPosition = m_WorldPos - m_ScrollWindow.worldPos + pos;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        m_OffsetPos = Vector2.zero;
        m_BeginPos = eventData.position;
        m_ScrollWindow.OnBeginDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        m_OffsetPos += m_BeginPos - eventData.position;
        m_ScrollWindow.OnDrag(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        m_ScrollWindow.OnEndDrag(eventData);
    }

    public void OnClick()
    {
        if ((m_OffsetPos.y <= ScrollWindow.instance.barSize) && (m_OffsetPos.y >= -ScrollWindow.instance.barSize))
        {
            MainCtrl.instance.RomLoad(m_Text.text);
        }
        m_OffsetPos = Vector2.zero;
    }


}
