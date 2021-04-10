using UnityEngine;
using System.Collections;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using goe.framework.util;
using UnityEngine.UI;

public class ScrollWindow : MonoBehaviour
//, IBeginDragHandler
//, IDragHandler
//, IEndDragHandler
{
    [SerializeField]
    //public GameObject m_ScrollWindowObj = null;
    //public ScrollWindow m_ScrollWindowScr = null;
    //public GameObject m_ScrollBar = null;

    //public GameObject m_FileViewArea = null;
    //public GameObject m_FileSelectButton = null;
    //public GameObject m_OptionButton = null;

    //private FileSelect m_FileSelect = null;

    private static ScrollWindow _instance;
    public static ScrollWindow instance
    {
        get
        {
            return _instance;
        }
    }

    public Vector2 worldPos
    {
        get
        {
            var pos = m_ScrollPos + m_OffsetPos;
            pos.x = 0;
            return pos;
        }
    }

    public int barSize
    {
        get { return 64; }
    }

    private Vector2 m_ScrollPos = Vector2.zero;
    public Vector2 scrollPos
    {
        get { return m_ScrollPos; }
        set { m_ScrollPos = value; }
    }

    private Vector2 m_BeginPos = Vector2.zero;
    public Vector2 beginPos
    {
        get { return m_BeginPos; }
        set { m_BeginPos = value; }
    }

    private Vector2 m_OffsetPos = Vector2.zero;
    public Vector2 offsetPos
    {
        get { return m_OffsetPos; }
        set { m_OffsetPos = value; }
    }
    private Vector3[] screenSize = new Vector3[4];


    private Vector2 m_WindowSize = Vector2.zero;
    public Vector2 windowSize
    {
        get { return m_WindowSize; }
        set { m_WindowSize = value; }
    }

    private Vector2 m_ScrollDelta = Vector2.zero;

    private List<Rom> m_AllRoms = new List<Rom>();
    private List<Rom> m_Roms = new List<Rom>();

    public class Rom
    {
        public static string FILE_NAME = "roms";
        public string m_Name { get; set; }
    }

    void Awake()
    {
        _instance = this;
    }

    void Start()
    {
        FileSelect.instance.onFileNameSelectDelegate = OnFileNameSelect;

        var textLoader = new TextLoader();
        m_AllRoms = textLoader.ReadCsvFile<Rom>(Rom.FILE_NAME, TextLoader.SeparatorType.slash);
        Debug.Log("COUNT:" + m_AllRoms.Count);
        m_Roms = new List<Rom>(m_AllRoms);

        // スクロールウィンドウのサイズを求める
        RectTransform textRect = this.GetComponent<RectTransform>();
        textRect.GetLocalCorners(screenSize);
        m_WindowSize = new Vector2(Mathf.Abs(screenSize[0].x) + Mathf.Abs(screenSize[2].x), Mathf.Abs(screenSize[0].y) + Mathf.Abs(screenSize[2].y));
        AllDraw();
    }

    void Update()
    {
        m_ScrollDelta = Vector2.Lerp(m_ScrollDelta, Vector2.zero, 0.04f);
        m_ScrollPos -= m_ScrollDelta;
        if (m_ScrollDelta != Vector2.zero)
            AllDraw();
    }

    // ScrollView内のファイル名パネルを構築
    private void AllDraw()
    {
        LimitCheck();
        var offset = Vector2.zero;

        Dictionary<string, FileNameBar> list = new Dictionary<string, FileNameBar>();
        var scrollPrims = this.GetComponentsInChildren<FileNameBar>();
        foreach (FileNameBar scrollPrim in scrollPrims)
        {
            list.Add(scrollPrim.id, scrollPrim);
        }

        var startPos = new Vector2(0, worldPos.y + barSize + barSize / 2);
        while (true)
        {
            var pos = startPos + offset;
            if (pos.y < (worldPos.y - (m_WindowSize.y + barSize - barSize / 2)))
                break;

            int id = -(int)pos.y / barSize;
            if (!list.ContainsKey("" + id))
            {
                if (id >= 0 && id < m_Roms.Count)
                {
                    var scrollBar = FileNameBar.Load(MainCtrl.instance.m_ScrollWindowObj);
                    scrollBar.Setup(MainCtrl.instance.m_ScrollWindowScr, new Vector2(0, -id * barSize), "" + id, m_Roms[id].m_Name);
                    list.Add(scrollBar.id, scrollBar);
                }
            }
            offset.y -= barSize;
        }
        if (m_WindowSize.y >= m_Roms.Count * barSize)
        {
            MainCtrl.instance.m_ScrollBar.SetActive(false);
        }
        else
        {
            MainCtrl.instance.m_ScrollBar.SetActive(true);
            var size = m_WindowSize.y / (m_Roms.Count * barSize);
            if (size <= 0.05f)
                size = 0.05f;
            MainCtrl.instance.m_ScrollBar.GetComponent<Scrollbar>().size = size;
            MainCtrl.instance.m_ScrollBar.GetComponent<Scrollbar>().SetValueWithoutNotify(-(worldPos.y / (m_Roms.Count * barSize - m_WindowSize.y)));
        }
    }

    // ドラッグ開始
    public void OnBeginDrag(PointerEventData eventData)
    {
        m_BeginPos = eventData.position;
    }

    // ドラッグ中
    public void OnDrag(PointerEventData eventData)
    {
        m_OffsetPos = m_BeginPos - eventData.position;

        AllDraw();
    }

    // ドラッグ終了
    public void OnEndDrag(PointerEventData eventData)
    {
        m_ScrollDelta = eventData.delta;
        m_ScrollPos += m_OffsetPos;
        m_OffsetPos = Vector2.zero;
        m_BeginPos = Vector2.zero;
    }

    // スクロール範囲のチェック
    public void LimitCheck()
    {
        if (m_Roms.Count * barSize < m_WindowSize.y)
        {
            m_ScrollDelta = Vector2.zero;
            m_ScrollPos = Vector2.zero;
            m_OffsetPos = Vector2.zero;
            m_BeginPos = Vector2.zero;
            return;
        }
        if (worldPos.y > 0)
            m_OffsetPos.y -= worldPos.y;
        else if (worldPos.y <= -(m_Roms.Count * barSize - m_WindowSize.y))
            m_OffsetPos.y -= worldPos.y + (m_Roms.Count * barSize - m_WindowSize.y);
    }

    public bool AreaCheck(Vector2 _worldPos)
    {
        var pos = _worldPos - worldPos;
        if ((pos.y < (-(m_WindowSize.y + barSize - barSize / 2))) ||
            (pos.y >= (barSize + barSize / 2)))
            return false;
        return true;
    }

    public void OnFileNameSelect(string str)
    {
        m_Roms.Clear();
        DeleteAllTitle();

        for (int cnt = 0; cnt < m_AllRoms.Count; cnt++)
        {
            if (m_AllRoms[cnt].m_Name.IndexOf(str, System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                m_Roms.Add(m_AllRoms[cnt]);
            }
        }

        m_ScrollDelta = Vector2.zero;
        m_ScrollPos = Vector2.zero;
        m_OffsetPos = Vector2.zero;
        m_BeginPos = Vector2.zero;

        AllDraw();
        Debug.Log(m_Roms.Count);
    }

    // 全てのタイトル名パネルを削除
    public void DeleteAllTitle()
    {
        var scrollPrims = this.GetComponentsInChildren<FileNameBar>();
        foreach (FileNameBar scrollPrim in scrollPrims)
        {
            DestroyImmediate(scrollPrim.gameObject);
        }
    }

    // スクロールバーを直接触った時
    public void onChangedScrollBar()
    {
        m_ScrollDelta = Vector2.zero;
        m_ScrollPos = Vector2.zero;
        m_OffsetPos = Vector2.zero;

        m_ScrollPos.y = -(m_Roms.Count * barSize - m_WindowSize.y) * MainCtrl.instance.m_ScrollBar.GetComponent<Scrollbar>().value;
        AllDraw();
    }
    public void onFileSelect()
    {
        MainCtrl.instance.m_FileViewArea.SetActive(true);
    }
}