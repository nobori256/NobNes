using UnityEngine;

//==========================================================================
//	@brief	画面端に置いたUIを、セーフエリアの内側へずらすコンポーネント
//	@note	スマホではノッチ（カメラの切り欠き）や角の丸みの部分がタッチできないため、
//			画面端ぎりぎりに置いたボタンが押せなくなることがあります。
//			起動時の配置を基準に、アンカーで寄せている辺のセーフエリア余白分だけ
//			anchoredPosition を補正します（左寄せなら左の余白、上寄せなら上の余白）。
//			また角の丸み対策として、端からの距離が最低 MIN_MARGIN_MM になるようにします。
//			端末の回転でセーフエリアが変わった場合も追従します。
//==========================================================================
public class SafeAreaOffset : MonoBehaviour
{
	private const float		MIN_MARGIN_MM = 3.0f;		// 画面端から最低限空ける距離(mm)

	private RectTransform	m_Rect = null;
	private Canvas			m_Canvas = null;
	private Vector2			m_BasePos = Vector2.zero;	// 補正前の位置
	private Rect			m_LastSafeArea;
	private Vector2Int		m_LastScreen;

	void Awake()
	{
		m_Rect = GetComponent<RectTransform>();
		m_Canvas = GetComponentInParent<Canvas>().rootCanvas;
		m_BasePos = m_Rect.anchoredPosition;
		Apply();
	}

	void Update()
	{
		if( Screen.safeArea != m_LastSafeArea || Screen.width != m_LastScreen.x || Screen.height != m_LastScreen.y )
			Apply();
	}

	private void Apply()
	{
		m_LastSafeArea = Screen.safeArea;
		m_LastScreen = new Vector2Int( Screen.width , Screen.height );

		// 画面ピクセル → キャンバス座標の変換係数
		float scale = ( m_Canvas != null && m_Canvas.scaleFactor > 0 ) ? m_Canvas.scaleFactor : 1.0f;

		// 角の丸み対策の最低余白（DPIが取れない端末では0）
		float minMargin = ( Screen.dpi > 0 ) ? Screen.dpi * MIN_MARGIN_MM / 25.4f / scale : 0.0f;

		Rect safe = Screen.safeArea;
		float left		= safe.xMin / scale;
		float right		= ( Screen.width - safe.xMax ) / scale;
		float bottom	= safe.yMin / scale;
		float top		= ( Screen.height - safe.yMax ) / scale;

		Vector2 pos = m_BasePos;
		Vector2 min = m_Rect.anchorMin;
		Vector2 max = m_Rect.anchorMax;

		if( min.x == 0 && max.x == 0 )
			pos.x = Mathf.Max( m_BasePos.x + left , minMargin );
		else if( min.x == 1 && max.x == 1 )
			pos.x = Mathf.Min( m_BasePos.x - right , -minMargin );

		if( min.y == 1 && max.y == 1 )
			pos.y = Mathf.Min( m_BasePos.y - top , -minMargin );
		else if( min.y == 0 && max.y == 0 )
			pos.y = Mathf.Max( m_BasePos.y + bottom , minMargin );

		m_Rect.anchoredPosition = pos;
	}
}
