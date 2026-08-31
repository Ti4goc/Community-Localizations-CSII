# AVISO: testámos aplicar o output deste script diretamente a strings do
# ar-SA.json (glifos de forma de apresentação árabe pré-invertidos) e causou
# um crash / corrupção de memória no jogo (System.OutOfMemoryException ao
# carregar o ar-SA.loc, texto JSON a "vazar" para a UI). Não usar o output
# diretamente sem investigar mais a fundo porque o motor rejeita mal esses
# caracteres.

import json
import arabic_reshaper
from bidi.algorithm import get_display


def fix_text(text):
    if isinstance(text, str):
        # Conecta as letras e inverte a ordem para a engine LTR do jogo
        reshaped = arabic_reshaper.reshape(text)
        return get_display(reshaped)
    return text


input_file = "Localization/ar-SA/Vanilla/ar-SA.json"
output_file = "convert_arabic_test_output.json"

print("A converter ficheiro (modo de teste, não sobrescreve o original)...")

with open(input_file, "r", encoding="utf-8") as f:
    data = json.load(f)

converted_data = {key: fix_text(value) for key, value in data.items()}

with open(output_file, "w", encoding="utf-8") as f:
    json.dump(converted_data, f, ensure_ascii=False, indent=2)

print(f"Done! Ficheiro de teste guardado em: {output_file}")
