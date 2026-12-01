using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Negocios: find out which questionnaire the person needs and then answer questions about their area.
/// After a wrong answer there is a different question.
/// </summary>
public class InterviewActivity : MissionActivity
{
    [Header("Entrevista")]
    [SerializeField] private PixelText titleText;
    [SerializeField] private Image person;
    [Tooltip("Una por nivel: Mercadotecnia, Recursos Humanos y Finanzas.")]
    [SerializeField] private Sprite[] personSprites;
    [SerializeField] private PixelText questionText;
    [SerializeField] private PixelText progressText;
    [SerializeField] private Button[] answerButtons;
    [Tooltip("El texto de cada boton, en el mismo orden.")]
    [SerializeField] private PixelText[] answerTexts;

    private struct Question
    {
        public string Text;
        public string[] Answers; // the first one is correct

        public Question(string text, params string[] answers)
        {
            Text = text;
            Answers = answers;
        }
    }

    private const int QuestionsToPass = 3;

    private static readonly string[] AreaNames = { "Mercadotecnia", "Recursos Humanos", "Finanzas" };

    // What each person needs, in the same order as AreaNames
    private static readonly Question[] Needs =
    {
        new Question("Soy de Mercadotecnia y quiero saber qué piensan los clientes. ¿Qué cuestionario necesito?",
            "Satisfacción del cliente", "Clima laboral", "Control de gastos"),
        new Question("Soy de Recursos Humanos y quiero saber cómo se siente el personal. ¿Qué cuestionario necesito?",
            "Clima laboral", "Satisfacción del cliente", "Control de gastos"),
        new Question("Soy de Finanzas y quiero saber en qué usamos el dinero. ¿Qué cuestionario necesito?",
            "Control de gastos", "Satisfacción del cliente", "Clima laboral")
    };

    private static readonly Question[][] Questions =
    {
        new[]
        {
            new Question("¿Para qué sirve un estudio de mercado?",
                "Para conocer clientes y competencia", "Para calcular los sueldos", "Para contar el inventario", "Para reparar el equipo"),
            new Question("¿Qué es el público objetivo?",
                "El grupo al que se quiere vender", "Todo el personal de la empresa", "Los dueños de la empresa", "Los proveedores"),
            new Question("¿Cuál es una de las 4 P de la mercadotecnia?",
                "Precio", "Puntualidad", "Personalidad", "Paciencia"),
            new Question("¿Qué ayuda a distinguir un producto de los demás?",
                "Su marca y lo que ofrece", "Su número de inventario", "La fecha de su factura", "El horario de la oficina")
        },
        new[]
        {
            new Question("¿Qué mide una encuesta de clima laboral?",
                "Cómo se siente el personal", "La temperatura de la oficina", "Las ventas del mes", "El precio de los productos"),
            new Question("¿Para qué sirve la capacitación?",
                "Para mejorar habilidades de trabajo", "Para subir los precios", "Para contar la mercancía", "Para cobrar las facturas"),
            new Question("¿Qué muestra un organigrama?",
                "Los puestos y cómo se relacionan", "Las ganancias del año", "Los productos más vendidos", "Las rutas de entrega"),
            new Question("¿Cuál es el objetivo del reclutamiento?",
                "Encontrar candidatos para un puesto", "Buscar nuevos clientes", "Comprar más equipo", "Pagar las deudas")
        },
        new[]
        {
            new Question("Si vendes $500 y todos tus costos suman $300, ¿cuánto ganas?",
                "$200", "$300", "$500", "$800"),
            new Question("¿Para qué sirve un presupuesto?",
                "Para planear ingresos y gastos", "Para elegir al personal", "Para diseñar un logotipo", "Para medir el clima laboral"),
            new Question("¿Cuándo se llega al punto de equilibrio?",
                "Cuando ingresos y costos son iguales", "Cuando se contrata personal", "Cuando se acaba el inventario", "Cuando se abre otra sucursal"),
            new Question("¿Cuál de estos suele ser un costo fijo?",
                "La renta mensual del local", "El material de cada producto", "El empaque de cada producto", "La comisión por cada venta")
        }
    };

    private readonly List<Question> upcoming = new List<Question>();
    private Question current;
    private string[] shownAnswers;
    private int correctCount;

    // Each level is a person from a different area
    private int AreaIndex => Level - 1;

    protected override void StartGame()
    {
        correctCount = 0;
        titleText.text = $"Entrevista: {AreaNames[AreaIndex]}";
        person.sprite = personSprites[AreaIndex];

        upcoming.Clear();
        foreach (Question question in Questions[AreaIndex])
        {
            upcoming.Insert(Random.Range(0, upcoming.Count + 1), question);
        }
        Ask(Needs[AreaIndex]);
    }

    protected override void UpdateGame()
    {
        for (int i = 0; i < shownAnswers.Length; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))
            {
                Answer(i);
                return;
            }
        }
    }

    private void Ask(Question question)
    {
        current = question;
        questionText.text = question.Text;
        progressText.text = $"Respuestas correctas: {correctCount} / {QuestionsToPass}";

        List<string> shuffled = new List<string>();
        foreach (string answer in question.Answers) shuffled.Insert(Random.Range(0, shuffled.Count + 1), answer);
        shownAnswers = shuffled.ToArray();

        for (int i = 0; i < answerButtons.Length; i++)
        {
            bool isUsed = i < shownAnswers.Length;
            answerButtons[i].gameObject.SetActive(isUsed);
            if (isUsed) answerTexts[i].text = $"{i + 1}. {shownAnswers[i]}";
        }
    }

    /// <summary>Called by the answer buttons (On Click, 0 to 3).</summary>
    public void Answer(int index)
    {
        if (!IsPlaying || index >= shownAnswers.Length) return;

        bool choosingForm = correctCount == 0;
        if (shownAnswers[index] == current.Answers[0])
        {
            correctCount++;
            if (correctCount >= QuestionsToPass)
            {
                progressText.text = $"Respuestas correctas: {correctCount} / {QuestionsToPass}";
                Solve("¡Cuestionario completo!");
                return;
            }
            ShowFeedback(choosingForm ? "¡Ese es! Ahora responde sus preguntas." : "¡Correcto!", PixelColors.Good);
            Ask(NextQuestion());
            return;
        }

        if (Mistake(choosingForm ? "Ese cuestionario no le sirve." : "Respuesta incorrecta. Intenta con otra pregunta."))
        {
            Ask(choosingForm ? current : NextQuestion());
        }
    }

    /// <summary>Takes the first question and leaves it at the end, so it only repeats after all the others.</summary>
    private Question NextQuestion()
    {
        Question question = upcoming[0];
        upcoming.RemoveAt(0);
        upcoming.Add(question);
        return question;
    }
}
