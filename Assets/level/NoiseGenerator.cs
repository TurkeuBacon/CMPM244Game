using UnityEngine;

public class NoiseGenerator {
    
    public static float[,] generate(int width, int height, float scale, int octaves, float persistance, float lacunarity, Vector2 offset = new Vector2(), int? seed = null) {
        if(!seed.HasValue) { seed = (int) Random.value; }
        System.Random rand = new System.Random(seed.Value);

        Vector2[] octaveOffsets = new Vector2[octaves];
        for(int o = 0; o < octaves; o++) {
            octaveOffsets[o] = new Vector2(
                rand.Next(-1_000_000, 1_000_000) + offset.x,
                rand.Next(-1_000_000, 1_000_000) + offset.y
            );
        }
        if(scale == 0) {
            scale = 0.0001f;
        }

        float[,] noise_map = new float[width, height];
        float maxNoiseHeight = float.MinValue;
        float minNoiseHeight = float.MaxValue;
        for(int j = 0; j < height; j++) {
            for(int i = 0; i < width; i++) {
				float amplitude = 1;
				float frequency = 1;
				float noiseValue = 0;
                for(int o = 0; o < octaves; o++) {
                    float perlinX = (i - width/2f) / scale * frequency + octaveOffsets[o].x;
                    float perlinY = (j - height/2f) / scale * frequency + octaveOffsets[o].y;
                    
					float perlinValue = Mathf.PerlinNoise (perlinX, perlinY) * 2 - 1;
					noiseValue += perlinValue * amplitude;

					amplitude *= persistance;
					frequency *= lacunarity;
                }
				if (noiseValue > maxNoiseHeight) {
					maxNoiseHeight = noiseValue;
				}
                if (noiseValue < minNoiseHeight) {
					minNoiseHeight = noiseValue;
				}
                noise_map[i, j] = noiseValue;
            }
        }

		for (int j = 0; j < height; j++) {
			for (int i = 0; i < width; i++) {
				noise_map[i, j] = Mathf.InverseLerp(minNoiseHeight, maxNoiseHeight, noise_map[i, j]);
			}
		}

        return noise_map;
    }

}
