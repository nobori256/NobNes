using goe.nes.setting;
using ICSharpCode.SharpZipLib.Zip;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

//==========================================================================
//	@brief	エミュレータ全体の進行管理・UI制御を行うメインクラス
//	@note	ROMのロード（.nes / .zip）、解凍処理、NesEmuのインスタンス管理、
//			およびメッセージダイアログ等のUI表示切り替えを統括します。
//==========================================================================
public class MainCtrl : MonoBehaviour
{
	// 公開メンバ変数 (Inspector / 外部参照用) 
	[SerializeField]
	public Text			m_PreLoadRom = null;			// 最初に読み込むROM名

	public GameObject	m_ScrollWindowObj = null;		// スクロールウィンドウの親オブジェクト
	public ScrollWindow	m_ScrollWindowScr = null;		// スクロール制御スクリプト
	public GameObject	m_ScrollBar = null;				// スクロールバーUI

	public GameObject	m_FileViewArea = null;			// ファイルリスト表示エリア
	public GameObject	m_FileSelectButton = null;		// ファイル選択実行ボタン
	public GameObject	m_OptionButton = null;			// オプション設定ボタン

	public GameObject	m_MessageDialog = null;			// エラー等を表示するダイアログ
	public Text			m_MessageDialogText = null;		// ダイアログ内のメッセージテキスト

	public GameObject	m_NesTextureObj = null;			// ゲーム画面描画用のRawImage
	public GameObject	m_ChrVramDebugObj = null;		// CHRデバッグ表示用のRawImage
	public GameObject	m_MapVramDebugObj = null;		// VRAMデバッグ表示用のRawImage
	public GameObject	m_BgPalVramDebugObj = null;		// VRAMデバッグ表示用のRawImage
	public GameObject	m_SprPalVramDebugObj = null;	// VRAMデバッグ表示用のRawImage

	public Canvas		m_RootCanvas = null;			// ルートキャンバス
	public Vector2		m_ScreenSize = Vector2.zero;	// 取得したスクリーンサイズ

	// 非公開メンバ変数
	private NesEmu m_NesEmu = null;						// 現在実行中のエミュレータ本体インスタンス

	private static MainCtrl _instance;					// シングルトンインスタンス
	public static MainCtrl instance
	{
		get { return _instance; }
	}

	//================================================
	//	@brief	インスタンスの初期化
	//================================================
	void Awake()
	{
		_instance = this;
	}

	//================================================
	//	@brief	起動時の初期設定
	//	@note	フレームレートの固定、物理演算更新間隔の調整、
	//			キャンバスサイズに基づいたスクリーン座標の取得を行います。
	//================================================
	void Start()
	{
		// 描画を60フレームに固定
		Application.targetFrameRate = 60;

		// 複数モニタ使用時の設定（Unity内部設定のリセット）
		PlayerPrefs.SetInt( "UnitySelectMonitor" , 0 );

		// 物理演算の更新間隔を60fpsに同期
		Time.fixedDeltaTime = 1.0f / Application.targetFrameRate;

		// ルートキャンバスから論理スクリーンサイズを取得
		if( m_RootCanvas != null )
		{
			var rectTransform = m_RootCanvas.GetComponent<RectTransform>();
			m_ScreenSize = rectTransform.rect.size;
		}

		if( m_PreLoadRom != null)
		{
			RomLoad( m_PreLoadRom.text );
		}
	}

	//================================================
	//	@brief	ROMの読み込み処理開始
	//	@param	ronName 読み込むROMファイル名（拡張子付き）
	//	@note	既存のエミュレータを破棄し、非同期でロードを開始します。
	//================================================
	public void RomLoad( String ronName )
	{
		// 現在のエミュレータを正常終了・破棄させる
		RomExit( null );

		// 読み込みコルーチンを実行
		StartCoroutine( onClick( ronName ) );
	}

	//================================================
	//	@brief	エミュレータの終了・破棄処理
	//	@param	errorCode NESエンジン側から返されるエラー情報。正常終了時はnull。
	//	@note	NesEmuインスタンスを破棄し、エラーがある場合はダイアログ、
	//			ない場合はファイルリスト画面へ戻します。
	//================================================
	public void RomExit( NesMain.ErrorResult errorCode )
	{
		var code = 0;
		var type = 0;
		var flag = false;

		// エラー情報の解析
		if( errorCode != null )
		{
			code = errorCode.ErrorCode;
			type = errorCode.ErrorType;
			flag = true;
		}

		// 実行中のエミュレータオブジェクトを破棄
		if( m_NesEmu != null )
		{
			m_NesEmu.DestroyEmu();
		}
		m_NesEmu = null;

		// 画面の遷移制御
		if( flag )
		{
			// エラー種別に応じたメッセージ表示
			switch( type )
			{
				case -1:
					m_MessageDialogText.text = "Mapper is not supported.(" + code + ")";
				break;
				case -2:
					m_MessageDialogText.text = "undefined instruction.(" + code + ")";
				break;
			}
			m_MessageDialog.SetActive( true );
		}
		else
		{
			// 正常時：ファイルリストを再表示
			if( m_FileViewArea != null )
				m_FileViewArea.SetActive( true );
		}
	}

	//================================================
	//	@brief	ROMロードの非同期シーケンス
	//	@param	ronName 処理対象のファイル名
	//	@note	拡張子がzipの場合は解凍処理を、nesの場合は直接パス生成を行い
	//			最終的にNesEmuの生成とセットアップを行います。
	//================================================
	public IEnumerator onClick( String ronName )
	{
		string ext = Path.GetExtension( ronName ).ToLower();
		string loadFilePath = "";

		// 拡張子判定
		if( ext == ".nes" )
		{
			// .nes：一時ディレクトリ(TMP)を確認し、なければROMフォルダからパスを生成
			loadFilePath = Path.Combine( NesDefine.TMP_PATH , ronName );

			if( !File.Exists( loadFilePath ) && File.Exists( Path.Combine( NesDefine.ROM_PATH , ronName ) ) )
			{
				loadFilePath = Path.Combine( NesDefine.ROM_PATH , ronName );
			}
		}
		else if( ext == ".zip" )
		{
			// .zip：ダウンロードおよび解凍プロセス
			string zipPath = Path.Combine( NesDefine.ROM_PATH , ronName );

			// ローカルにZIPがない場合はサーバーから取得
			if( !File.Exists( zipPath ) )
			{
				yield return StartCoroutine(Download( NesDefine.DOWNLOAD_URL , ronName , NesDefine.ROM_PATH ) );
			}

			// 解凍先(TMP)を掃除し、文字コードを指定して解凍実行
			ClearTmpDirectory();
			ICSharpCode.SharpZipLib.Zip.ZipConstants.DefaultCodePage = System.Text.Encoding.UTF8.CodePage;
			DecompressFilesByCSharpZip( zipPath, NesDefine.TMP_PATH );

			// 解凍された.nesファイルのパスを確定
			loadFilePath = Path.ChangeExtension( Path.Combine( NesDefine.TMP_PATH , ronName ) , ".nes" );
		}

		// --- 実ファイルの存在確認とエミュレータ起動 ---
		if( File.Exists( loadFilePath ) )
		{
			m_NesEmu = NesEmu.Load( this.gameObject );
			m_NesEmu.Setup( loadFilePath );

			// ゲームが始まったらファイルリストを非表示にする
			if( m_FileViewArea != null )
				m_FileViewArea.SetActive( false );
		}
		else
		{
			Debug.LogWarning( "ROM file not found: " + loadFilePath );
		}

		yield return null;
	}

	//================================================
	//	@brief	一時ディレクトリ内のファイルクリーンアップ
	//	@note	解凍前等に、TMP_PATH内の全ファイルを物理削除します。
	//================================================
	private void ClearTmpDirectory()
	{
		if( !Directory.Exists( NesDefine.TMP_PATH ) )
			return;

		string[] filePaths = Directory.GetFiles( NesDefine.TMP_PATH );
		foreach( string filePath in filePaths )
		{
			try
			{
				File.SetAttributes( filePath , FileAttributes.Normal );
				File.Delete( filePath );
			}
			catch( Exception e )
			{
				Debug.LogWarning( "Delete failed: " + filePath + " (" + e.Message + ")" );
			}
		}
	}

	//================================================
	//	@brief	サーバーからのファイルダウンロード
	//	@param	url ダウンロード元のベースURL
	//	@param	filename 対象のファイル名
	//	@param	savePath 保存先のディレクトリパス
	//================================================
	private IEnumerator Download( string url , string filename , string savePath )
	{
		var uri = new Uri( url + "/" + filename );
		Debug.Log( "Download starting: " + uri );
		yield return null;

		// 自作クラスHtml.Instance経由でGETリクエストを送信
		var www = Html.Instance.GET( uri.AbsoluteUri );
		while( !www.isDone )
			yield return null;

		// 取得したデータを保存
		File.WriteAllBytes( savePath + "/" + filename , www.bytes );
	}

	//================================================
	//	@brief	CSharpZipLibを使用した解凍処理の実装
	//	@param	zipFileName ZIPファイルへのフルパス
	//	@param	dirName 解凍先ディレクトリへのパス
	//================================================
	private void DecompressFilesByCSharpZip( string zipFileName , string dirName )
	{
		var fastZip = new FastZip();
		fastZip.CreateEmptyDirectories = true;
		fastZip.RestoreAttributesOnExtract = false;
		fastZip.RestoreDateTimeOnExtract = true;

		// 解凍実行
		fastZip.ExtractZip(zipFileName, dirName, FastZip.Overwrite.Prompt, 
			new FastZip.ConfirmOverwriteDelegate( fastZip_ConfirmOverwrite ) , null , null , true );
	}

	//================================================
	//	@brief	解凍時のファイル上書き確認用デリゲート
	//	@return	常にtrue（強制的に上書きを行う）
	//================================================
	private bool fastZip_ConfirmOverwrite( string fileName )
	{
		return true;
	}

	//================================================
	//	@brief	エラーダイアログ上のOKボタン押下時処理
	//================================================
	public void onDialogButtonClick()
	{
		m_MessageDialog.SetActive( false );
		if( m_FileViewArea != null )
			m_FileViewArea.SetActive( true );
	}

	//================================================
	//	@brief	ファイル閲覧画面の「戻る」ボタン押下時処理
	//================================================
	public void onFileViewWindouReturnButtonClick()
	{
		if( m_FileViewArea != null )
			m_FileViewArea.SetActive( false );
	}

	//================================================
	//	@brief	オプションメニューボタン押下時処理
	//================================================
	public void onOptionButtonClick()
	{
		// TODO: 設定画面の表示ロジック等
	}
}