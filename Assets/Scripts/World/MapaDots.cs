/// Small symbols for the two maps (nothing to click on): things you can recognise from the road. The map screen draws them, see World/WorldMap.cs.
public static class MapaDots
{
    public static readonly (string kind, float x, float z)[] Dots = {
        // Vila
        ("church", -97, 30), ("bench", -92, 13), ("bench", -102, 13), ("tree", -88, 17), ("tree", -106, 17), ("field", -88, 172), ("house", -48, 12), ("house", 55, 12), ("house", -122, 13), ("house", -92, 128), ("house", -45, 128), ("house", 3, 128), ("house", 98, 128), ("house", -94, 152), ("house", -12, 152), ("house", 44, 152), ("house", 96, 152), ("house", 146, 72), ("house", 162, 52), ("house", -162, 62), ("house", -138, 86), ("tree", 60, 60), ("tree", 92, 78), ("tree", -40, 80), ("tree", -75, 62), ("tree", 118, 40), ("tree", -20, 100), ("tree", 125, 108), ("palm", 110, 143), ("palm", -30, 143), ("palm", 172, 79), ("palm", 172, 61),
        // junkyard
        ("crane", 28, 115),
        // Centro
        ("fountain", -84, 262), ("tree", -95, 272), ("tree", -73, 272), ("tree", -95, 252), ("tree", -73, 252), ("bench", -84, 250), ("house", -61, 170), ("house", -44, 187), ("house", -61, 204), ("house", -160, 250), ("house", -160, 280), ("house", -160, 325), ("house", -70, 320), ("house", -24, 235), ("house", -24, 262), ("house", -94, 374), ("house", -55, 374), ("crane", -26, 300), ("tent", -96, 312), ("tent", -96, 296), ("flag", -150, 347), ("flag", -183, 316), ("tent", -203, 331),
        // Lara's farm and the old road
        ("barn", -222, 224), ("house", -204, 226), ("tree", -210, 203), ("tree", -240, 190), ("tree", -246, 165), ("field", -192, 224),
        // Serra
        ("flag", -537, 216), ("tent", -536, 226), ("bench", -528, 212), ("tree", -330, 160), ("tree", -372, 180), ("tree", -430, 178), ("tree", -495, 190), ("tree", -440, 240), ("tree", -388, 252), ("tree", -340, 300), ("tree", -430, 300), ("tree", -500, 290), ("tree", -590, 210), ("tree", -600, 160), ("tree", -620, 60), ("tree", -560, 20), ("tree", -580, -40), ("tree", -520, -90), ("tree", -600, -130), ("rock", -600, 104), ("rock", -575, 118), ("rock", -470, 235), ("rock", -550, -10), ("cross", -400, 170),
        // beach road and farm
        ("barn", -150, -31), ("house", -164, -42), ("field", -165, -70), ("tree", -90, -95), ("palm", -92, -160), ("palm", -80, -176), ("palm", -92, -196), ("palm", -76, -200), ("cross", 110, -190), ("tree", -145, -120),
        // valley and village
        ("church", -327, -26), ("barn", -290, -28), ("barn", -338, -16), ("house", -314, -56), ("house", -297, -56), ("house", -270, -56), ("fountain", -320, -37), ("tree", -333, -38), ("tree", -307, -13), ("flag", -248, -112), ("tree", -360, 10), ("rock", -327, 45), ("tree", -375, -20), ("tree", -250, -30),
        // beach
        ("house", -371, -247), ("house", -309, -247), ("house", -268, -247), ("house", -224, -247), ("house", -186, -247), ("house", -430, -240), ("tree", -245, -243), ("palm", -390, -278), ("palm", -352, -278), ("palm", -318, -278), ("palm", -282, -278), ("palm", -246, -278), ("palm", -210, -278), ("palm", -176, -278), ("tent", -330, -284), ("tent", -300, -284), ("tent", -262, -284), ("tent", -226, -284), ("boat", -312, -345), ("boat", -286, -338), ("boat", -384, -300), ("flag", -300, -368),
        // race track and fair
        ("flag", 200, 70), ("flag", 214, 62), ("flag", 340, 40), ("tent", 230, 84), ("tent", 244, 84), ("tree", 180, 110), ("tree", 176, 32) };
}
