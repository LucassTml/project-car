using UnityEngine;

/// UV rectangles of the pictures of the workshop styles (written by Tools/visual_art.py): added to the ones of DecorCells.
public static class VisualCells
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Add()
    {
        var u = DecorCells.Uv;
        u["v_sign/mec2"] = new Vector4(0.00049f, 0.79541f, 0.43896f, 0.99951f);
        u["v_sign/corrida2"] = new Vector4(0.44287f, 0.79541f, 0.88135f, 0.99951f);
        u["v_sign/limpa2"] = new Vector4(0.00049f, 0.58740f, 0.43896f, 0.79150f);
        u["v_sign/rua2"] = new Vector4(0.44287f, 0.58740f, 0.88135f, 0.79150f);
        u["v_sign/mec"] = new Vector4(0.00049f, 0.46533f, 0.99951f, 0.58350f);
        u["v_sign/corrida"] = new Vector4(0.00049f, 0.34326f, 0.99951f, 0.46143f);
        u["v_sign/limpa"] = new Vector4(0.00049f, 0.22119f, 0.99951f, 0.33936f);
        u["v_sign/rua"] = new Vector4(0.00049f, 0.09912f, 0.99951f, 0.21729f);
        u["v_deco/ad_fusca"] = new Vector4(0.00036f, 0.70820f, 0.18381f, 0.99959f);
        u["v_deco/ad_opala"] = new Vector4(0.18669f, 0.70820f, 0.37014f, 0.99959f);
        u["v_deco/ad_kombi"] = new Vector4(0.37302f, 0.70820f, 0.55647f, 0.99959f);
        u["v_deco/ad_cg"] = new Vector4(0.55935f, 0.70820f, 0.74281f, 0.99959f);
        u["v_deco/ad_gp"] = new Vector4(0.74568f, 0.70820f, 0.92914f, 0.99959f);
        u["v_deco/ad_puma"] = new Vector4(0.00036f, 0.41356f, 0.18381f, 0.70495f);
        u["v_deco/calend"] = new Vector4(0.18669f, 0.46226f, 0.33705f, 0.70495f);
        u["v_deco/graf_graxa"] = new Vector4(0.33993f, 0.51907f, 0.77086f, 0.70495f);
        u["v_deco/graf_v8"] = new Vector4(0.77374f, 0.51907f, 0.97446f, 0.70495f);
        u["v_deco/graf_torque"] = new Vector4(0.00036f, 0.22443f, 0.43129f, 0.41031f);
        u["v_deco/pl_gas"] = new Vector4(0.43417f, 0.24067f, 0.54137f, 0.41031f);
        u["v_deco/info_torque"] = new Vector4(0.54424f, 0.24067f, 0.75935f, 0.41031f);
        u["v_deco/info_carro"] = new Vector4(0.76223f, 0.24067f, 0.97734f, 0.41031f);
        u["v_deco/pl_oleo"] = new Vector4(0.00036f, 0.10024f, 0.15072f, 0.22119f);
        u["v_deco/pl_pneu"] = new Vector4(0.15360f, 0.10024f, 0.30396f, 0.22119f);
        u["v_deco/pl_guar"] = new Vector4(0.30683f, 0.10024f, 0.41403f, 0.22119f);
        u["v_deco/info_5s"] = new Vector4(0.41691f, 0.10024f, 0.56727f, 0.22119f);
        u["v_deco/num0"] = new Vector4(0.57014f, 0.11810f, 0.66151f, 0.22119f);
        u["v_deco/num1"] = new Vector4(0.66439f, 0.11810f, 0.75576f, 0.22119f);
        u["v_deco/num2"] = new Vector4(0.75863f, 0.11810f, 0.85000f, 0.22119f);
        u["v_deco/num3"] = new Vector4(0.85288f, 0.11810f, 0.94424f, 0.22119f);
        u["v_deco/pl_bat"] = new Vector4(0.00036f, 0.00041f, 0.15072f, 0.09700f);
        u["v_deco/pl_nao"] = new Vector4(0.15360f, 0.01664f, 0.30396f, 0.09700f);
        u["v_deco/pl_ferv"] = new Vector4(0.30683f, 0.01664f, 0.45719f, 0.09700f);
        u["v_deco/madeira"] = new Vector4(0.46007f, 0.01989f, 0.73561f, 0.09700f);
    }
}
