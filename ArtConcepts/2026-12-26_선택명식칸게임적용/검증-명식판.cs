using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using Cheonmyeongrok;

// 별도 임시 프로젝트에서만 실행한다. 원정 저장·사용자 에디터·게임 소스에는 접근하지 않는다.
public class BoardReview : MonoBehaviour
{
    const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
    Sanctuary board;
    DefenseRun state;
    MethodInfo draw;
    string output;
    bool ready;
    static FieldInfo Field(string name) => typeof(Sanctuary).GetField(name, Flags);

    IEnumerator Start()
    {
        output = Environment.GetEnvironmentVariable("BOARD_REVIEW_OUTPUT");
        Directory.CreateDirectory(output);
        Application.runInBackground = true;
        yield return null;
        board = UnityEngine.Object.FindAnyObjectByType<Sanctuary>();
        board.enabled = false;
        state = new DefenseRun { phase = DefenseRun.Phase.Prepare, spun = true, essence = 20, hand = new[] { 4, 45, 23, 4 } };
        Field("run").SetValue(board, state);
        Field("data").SetValue(board, JsonUtility.FromJson<DefenseData>(Resources.Load<TextAsset>("DefenseData").text));
        draw = typeof(Sanctuary).GetMethod("DrawBoard", Flags);
        CheckGeometry();
        ready = true;
        for (int i = 0; i < 40; i++) yield return null;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(output, "확인-Unity실제렌더-원본명식.png"));
        for (int i = 0; i < 10; i++) yield return null;
        state.hand = new[] { 50, 6, 48, 11 }; // 목·화·금·수 및 양음 확인
        for (int i = 0; i < 15; i++) yield return null;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(output, "확인-Unity실제렌더-오행.png"));
        for (int i = 0; i < 10; i++) yield return null;
        state.hand = new[] { 4, 4, 4, 4 };
        for (int i = 0; i < 15; i++) yield return null;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(output, "확인-Unity실제렌더-공명4개.png"));
        for (int i = 0; i < 10; i++) yield return null;
        state.spun = false;
        for (int i = 0; i < 30; i++) yield return null;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(output, "확인-Unity실제렌더-소환완료.png"));
        for (int i = 0; i < 15; i++) yield return null;
        File.AppendAllText(Path.Combine(output, "검사-Unity.txt"), "원본 예시·오행·공명4개·소환완료 렌더 완료\n");
        Application.Quit(0);
    }

    void CheckGeometry()
    {
        object layout = typeof(Sanctuary).GetProperty("Layout", Flags).GetValue(null);
        var pillars = (Array)layout.GetType().GetField("pillars").GetValue(layout);
        var tile = typeof(Sanctuary).GetMethod("BoardTileRect", Flags);
        var control = typeof(Sanctuary).GetMethod("BoardControlTileRect", Flags);
        float scale = (float)typeof(Sanctuary).GetProperty("BoardReferenceScale", Flags).GetValue(null);
        foreach (var p in pillars)
        {
            Rect top = (Rect)tile.Invoke(null, new object[] { p, true });
            Rect bottom = (Rect)tile.Invoke(null, new object[] { p, false });
            if (Mathf.Abs(top.width / scale - 281) > .01f || top.height != 178 || bottom.height != 188 || top.y != 220 || bottom.y != 421)
                throw new Exception("원본 칸 좌표·비율 불일치");
            Rect previous = (Rect)control.Invoke(null, new object[] { p, false });
            if (Mathf.Abs(previous.yMax - 666) > .01f) throw new Exception("기존 기둥 리롤 좌표 변경");
        }
        for (int card = 0; card < 60; card++)
        {
            foreach (bool stem in new[] { true, false })
            {
                int index = stem ? DefenseRun.Stem(card) : DefenseRun.Branch(card);
                int element = stem ? DefenseRun.StemElement(card) : DefenseRun.BranchElements[index];
                string name = new[] { "wood", "fire", "earth", "metal", "water" }[element];
                if (!Resources.Load<Texture2D>("Art/ui/myeongsik-reference/tile-" + name + (index % 2 == 0 ? "-yang" : "-yin")))
                    throw new Exception("명식 칸 자산 누락");
            }
        }
        File.WriteAllText(Path.Combine(output, "검사-Unity.txt"), "4기둥 원본 좌표·종횡비 및 기존 기둥 리롤 위치 확인\n60갑자×2칸 자산 참조 확인\n");
    }

    void OnGUI()
    {
        if (!ready) return;
        var font = Resources.Load<Font>("Cheonmyeongrok");
        if (Field("text").GetValue(board) == null)
        {
            Field("text").SetValue(board, new GUIStyle(GUI.skin.label) { font = font, richText = true });
            Field("button").SetValue(board, new GUIStyle(GUI.skin.button) { font = font, richText = true });
        }
        foreach (int size in new[] { 23, 25, 29, 71 })
            font.RequestCharactersInTexture("甲乙丙丁戊己庚辛壬癸子丑寅卯辰巳午未申酉戌亥木火土金水무기정진용유닭해돼지양음공명성체영수×234", size);
        GUI.matrix = Matrix4x4.TRS(new Vector3(45, 60), Quaternion.identity, new Vector3(2.5f, 2.5f, 1));
        draw.Invoke(board, new object[] { new Rect(0, 0, 500, 0) });
    }
}
