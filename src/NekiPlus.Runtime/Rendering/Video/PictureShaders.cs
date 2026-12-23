namespace NekiPlus.Runtime.Rendering.Video
{
    public static class PictureShaders
    {
        public const string Vertex = @"
attribute vec2 corner;
varying vec2 place;
void main()
{
    place = corner;
    gl_Position = vec4(corner * 2.0 - 1.0, 0.0, 1.0);
}";

        public const string Weigh = @"
varying vec2 place;
uniform sampler2D picture;
uniform float weight;
void main()
{
    gl_FragColor = texture2D(picture, place) * weight;
}";

        // One channel, as video encoders want it: full-size brightness on
        // top, half-size colour below. It also turns the picture upright.
        public const string ToVideo = @"
uniform sampler2D picture;
uniform vec2 size;
vec3 look(vec2 at)
{
    return texture2D(picture, vec2(at.x, size.y - at.y) / size).rgb;
}
float bright(vec3 c)
{
    return dot(c, vec3(0.2126, 0.7152, 0.0722));
}
void main()
{
    vec2 pixel = floor(gl_FragCoord.xy);
    float value;
    if (pixel.y < size.y)
    {
        value = (16.0 + 219.0 * bright(look(pixel + 0.5))) / 255.0;
    }
    else
    {
        vec2 block = floor(vec2(pixel.x / 2.0, pixel.y - size.y));
        vec3 c = look(block * 2.0 + 1.0);
        float side = mod(pixel.x, 2.0) < 0.5
            ? (c.b - bright(c)) / 1.8556
            : (c.r - bright(c)) / 1.5748;
        value = (128.0 + 224.0 * side) / 255.0;
    }
    gl_FragColor = vec4(value);
}";
    }
}
