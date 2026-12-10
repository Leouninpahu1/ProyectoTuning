workspace "Turning / SUE" "Arquitectura implementada del experimento de conversación humano/IA. Revisada contra el código el 2026-11-25; las integraciones opcionales dependen de la configuración." {
    !impliedRelationships false

    model {
        participant = person "Participante" "Crea su sesión, conversa, registra emociones, contesta la encuesta y consulta sus resultados."
        interlocutor = person "Interlocutor humano" "Se une por código a una sesión Human y responde al participante."
        researcher = person "Investigador" "Consulta sesiones, resultados y encuestas con el rol Researcher."
        administrator = person "Administrador" "Administra usuarios y roles y consulta resultados con el rol Administrator."

        openai = softwareSystem "OpenAI / endpoint compatible" "Proveedor de generación de texto configurable; también admite un endpoint compatible, como Ollama." "External,Optional"
        openrouter = softwareSystem "OpenRouter" "Proveedor alternativo de generación de texto, disponible cuando se configura su clave." "External,Optional"
        embeddings = softwareSystem "Ollama de embeddings" "Servicio opcional de embeddings para la búsqueda semántica del filtro RAG." "External,Optional"
        smtp = softwareSystem "Servidor SMTP" "Entrega los enlaces de restablecimiento de contraseña cuando el correo está configurado." "External,Optional"

        sue = softwareSystem "Sistema experimental Turning / SUE" "Gestiona sesiones Human/AI, conversación, análisis emocional, expresiones, encuestas y resultados." {
            web = container "Aplicación web" "Interfaz Blazor Server; consume exclusivamente la API de Turning mediante clientes HTTP." "C# / .NET 10 / Blazor Interactive Server" {
                webAuth = component "Autenticación de la Web" "Login, registro, recuperación y estado de autenticación; BrowserTokenStore usa JS interop." "Razor / AuthSession / TokenAuthenticationStateProvider"
                webSessions = component "Sesiones y administración" "Crea, inicia y cierra sesiones; permite unión por código y administración según el rol." "Sessions.razor / Admin.razor / Settings.razor"
                webChat = component "Conversación" "Chat de participante e interlocutor; consulta cambios por HTTP cada 2 y 4 segundos respectivamente." "Conversations.razor / Interlocutor.razor"
                webSurvey = component "Encuestas" "Presenta el cuestionario, envía respuestas y permite consultar encuestas según permisos." "Surveys.razor / SurveyResultsPanel.razor"
                webResults = component "Resultados" "Consulta resultados persistidos y prepara su representación gráfica." "Results.razor / ResultsAnalysisReport"
                webAvatar = component "Emociones y avatar" "Muestra lecturas y autoinformes; representa la expresión con un símbolo. Unity sigue sin integrar." "Emotions.razor / Avatar.razor"
                webClients = component "Clientes HTTP de la API" "AuthApiClient, ExperimentSessionApiClient y SurveyApiClient adjuntan el token JWT a las peticiones." "C# / HttpClient / JSON"
            }

            api = container "API de Turning" "Host de los casos de uso, reglas de dominio, adaptadores y persistencia; autentica con JWT y aplica roles y propiedad de sesión." "C# / .NET 10 / ASP.NET Core" {
                http = component "Endpoints y control de acceso" "Controllers REST, autenticación JWT y SessionOwnershipFilter; delegan a los servicios del experimento." "ASP.NET Core Controllers / Filters"
                accounts = component "Cuentas y roles" "AuthService y PasswordResetService; registro Participant, acceso, asignación de roles y recuperación." "Application / Infrastructure.Security"
                sessions = component "Ciclo de vida y asignación" "ExperimentSessionService, BalancedAssignmentService y SessionSchedulerService gestionan condición, unión y expiración." "Application / Infrastructure.Services"
                turns = component "Turnos de conversación" "ConversationTurnService valida el acceso, guarda turnos y emociones y publica eventos persistidos." "Application / IConversationTurnService"
                orchestration = component "Orquestación Human/AI" "ConversationOrchestrator solo genera una respuesta para mensajes del participante en condición AI." "Application / IConversationOrchestrator"
                textEmotions = component "Análisis emocional del texto" "TextEmotionAnalysisService llama a EmotionsApiTextClassifier; si falla usa TextEmotionAnalyzer y su léxico local." "Application / ITextEmotionClassifierPort / Domain"
                guard = component "Filtro RAG previo al modelo" "RagConversationGuard usa una base de reglas embebida y embeddings opcionales; puede responder antes del LLM." "Infrastructure.AI.Guard / IConversationGuard"
                generation = component "Generación de texto" "TextGenerationRouter encadena proveedores compatibles con OpenAI y respaldo por reglas, con presupuesto y circuit breaker." "Infrastructure.AI / ITextGenerationPort"
                emotionAvatar = component "Lecturas y expresiones" "EmotionService guarda autoinformes y AvatarService obtiene la expresión actual o su estado neutral de respaldo." "Infrastructure.Services"
                surveys = component "Servicio de encuestas" "SurveyAppService obtiene la definición y guarda un único envío definitivo tras finalizar la sesión." "Infrastructure.Services / ISurveyService"
                reporting = component "Eventos y resultados" "EventService, ResultsService y AdminSurveyResultsService consultan datos por sesión y encuestas paginadas." "Infrastructure.Services"
                persistence = component "Persistencia del experimento" "Repositorios, ExperimentEventPublisher y TurningDbContext guardan cuentas, sesiones, turnos, emociones, expresiones y encuestas." "Infrastructure / EF Core 10"
                email = component "Envío de correo" "SmtpEmailSender entrega el enlace de recuperación por SMTP cuando está configurado." "Infrastructure.Email / IEmailSender"
            }

            database = container "Base de datos del experimento" "Fuente de verdad de cuentas, roles, sesiones, asignaciones, conversaciones, emociones, expresiones, encuestas y eventos." "SQL Server / EF Core migrations" "Database"

            emotionApi = container "API de emociones" "Servicio independiente del repositorio; Turning integra su clasificador de texto de forma opcional. Imagen, video y directo tienen endpoints propios." "Python / FastAPI / PyTorch" "Optional" {
                emotionRoutes = component "Endpoints de emociones" "Rutas /api/v1 de texto, imagen, video y sesiones WebSocket; validan autenticación, límites y disponibilidad de modelos." "FastAPI / app.api / app.deps"
                textEngine = component "Motor de texto" "Clasifica texto con RoBERTuito y alinea las probabilidades a siete clases canónicas." "PyTorch / app.engines.text_engine"
                visualEngine = component "Motor visual" "Detecta rostros y procesa imágenes o secuencias mediante Emo-AffectNet, ResNet50 y LSTM." "PyTorch / app.engines.visual_engine"
                mediaServices = component "Procesamiento de medios y sesiones" "Valida archivos, ejecuta jobs de video y mantiene ventanas de cámara y sesiones multimodales en vivo." "app.services.media / video / streams / live"
                fusion = component "Fusión y alineación" "Combina probabilidades de texto y rostro y calcula oposición de valencias según la configuración experimental." "app.fusion / app.labels"
            }
        }

        // C1: contexto. Las dependencias externas son capacidades configurables, no una afirmación de despliegue.
        participant -> sue "Realiza el experimento y contesta la encuesta"
        interlocutor -> sue "Conversa en sesiones Human mediante un código de invitación"
        researcher -> sue "Consulta resultados y encuestas autorizados"
        administrator -> sue "Administra cuentas y consulta el experimento"
        sue -> openai "Solicita respuestas de IA si el proveedor está configurado" "HTTPS / JSON" "Optional"
        sue -> openrouter "Solicita respuestas de IA según la cadena configurada" "HTTPS / JSON" "Optional"
        sue -> embeddings "Obtiene embeddings si el filtro semántico está configurado" "HTTP(S) / JSON" "Optional"
        sue -> smtp "Entrega enlaces de restablecimiento si el correo está configurado" "SMTP" "Optional"

        // C2: contenedores. El circuito Blazor termina en la Web; el chat usa HTTP hacia la API.
        participant -> web "Usa sesiones, chat, emociones, avatar, encuesta y resultados" "HTTPS / circuito Blazor"
        interlocutor -> web "Se une a la sesión y conversa" "HTTPS / circuito Blazor"
        researcher -> web "Consulta resultados y encuestas" "HTTPS / circuito Blazor"
        administrator -> web "Administra usuarios y consulta el experimento" "HTTPS / circuito Blazor"
        web -> api "Consume endpoints autenticados; consulta cambios del chat por polling" "HTTP(S) / JSON / JWT"
        api -> database "Lee y escribe los datos del experimento" "EF Core / SQL Server"
        api -> emotionApi "Clasifica texto; respaldo léxico si el servicio no está configurado o falla" "HTTP(S) / POST /api/v1/emotions/text" "Optional"
        api -> openai "Genera texto con el proveedor configurado" "HTTP(S) / API compatible con OpenAI" "Optional"
        api -> openrouter "Genera texto con el proveedor alternativo configurado" "HTTPS / API compatible con OpenAI" "Optional"
        api -> embeddings "Obtiene embeddings para el filtro RAG" "HTTP(S) / JSON" "Optional"
        api -> smtp "Envía enlaces de restablecimiento" "SMTP" "Optional"

        // C3: la Web mantiene la frontera HTTP; no accede directamente a SQL ni a proveedores de IA.
        participant -> webAuth "Se registra e inicia sesión"
        participant -> webSessions "Gestiona su sesión"
        participant -> webChat "Envía y consulta mensajes"
        participant -> webSurvey "Contesta el cuestionario"
        participant -> webResults "Consulta sus resultados"
        participant -> webAvatar "Registra emociones y consulta la expresión"
        interlocutor -> webSessions "Se une por código"
        interlocutor -> webChat "Responde al participante"
        researcher -> webResults "Consulta resultados autorizados"
        researcher -> webSurvey "Consulta encuestas autorizadas"
        administrator -> webSessions "Administra sesiones y cuentas"
        administrator -> webResults "Consulta resultados"
        administrator -> webSurvey "Consulta encuestas"
        webAuth -> webClients "Autentica, registra y recupera cuentas"
        webSessions -> webClients "Gestiona sesiones y roles"
        webChat -> webClients "Envía mensajes y consulta turnos nuevos por HTTP"
        webSurvey -> webClients "Consulta y envía encuestas"
        webResults -> webClients "Obtiene resultados persistidos"
        webAvatar -> webClients "Consulta expresiones y guarda autoinformes"
        webClients -> api "Consume exclusivamente la API de Turning" "HTTP(S) / JSON / JWT"

        // C3: componentes del host API, incluidas las bibliotecas Application, Domain e Infrastructure.
        web -> http "Invoca endpoints REST autenticados" "HTTP(S) / JSON / JWT"
        http -> accounts "Registra, autentica y gestiona roles y recuperación"
        http -> sessions "Valida acceso y gestiona el ciclo de vida"
        http -> turns "Registra y consulta turnos"
        http -> emotionAvatar "Registra lecturas y consulta expresiones"
        http -> surveys "Obtiene y envía el cuestionario"
        http -> reporting "Consulta eventos, resultados y encuestas administrativas"
        accounts -> persistence "Persiste cuentas, auditoría de roles y recuperación"
        accounts -> email "Solicita la entrega del enlace de recuperación"
        email -> smtp "Envía el mensaje de recuperación" "SMTP" "Optional"
        sessions -> persistence "Guarda sesiones, condiciones, transiciones y eventos"
        turns -> persistence "Guarda turnos, lecturas emocionales, expresiones y eventos"
        emotionAvatar -> persistence "Guarda autoinformes y obtiene la expresión actual"
        surveys -> persistence "Lee la definición y guarda respuestas definitivas"
        reporting -> persistence "Consulta eventos, resultados y respuestas paginadas"
        persistence -> database "Consulta y persiste mediante TurningDbContext" "EF Core / SQL Server"

        turns -> textEmotions "Analiza solo el texto del participante para la lectura emocional y el contexto de IA"
        turns -> orchestration "Resuelve la respuesta del interlocutor según la condición"
        textEmotions -> emotionApi "Clasifica texto mediante EmotionsApiTextClassifier; llamada opcional" "HTTP(S) / POST /api/v1/emotions/text" "Optional"
        orchestration -> guard "Evalúa el mensaje antes de invocar el modelo"
        orchestration -> generation "Genera respuesta si la condición es AI y el filtro lo permite"
        guard -> embeddings "Calcula embeddings si están configurados; conserva respaldo léxico" "HTTP(S) / JSON" "Optional"
        generation -> openai "Invoca el proveedor compatible configurado" "HTTP(S) / chat/completions" "Optional"
        generation -> openrouter "Invoca el proveedor alternativo configurado" "HTTPS / chat/completions" "Optional"

        // C3: el único enlace de Turning al servicio Python es su ruta de texto.
        api -> emotionRoutes "Consume el clasificador de texto cuando está configurado" "HTTP(S) / POST /api/v1/emotions/text" "Optional"
        emotionRoutes -> textEngine "Clasifica texto"
        emotionRoutes -> visualEngine "Clasifica imágenes y detecta rostros"
        emotionRoutes -> mediaServices "Procesa archivos, video y sesiones WebSocket propias"
        emotionRoutes -> fusion "Combina modalidades en los endpoints multimodales"
        mediaServices -> textEngine "Clasifica texto durante la sesión multimodal"
        mediaServices -> visualEngine "Procesa secuencias de fotogramas"
        mediaServices -> fusion "Fusiona las ventanas visuales y el texto disponible"
    }

    views {
        systemContext sue "C1-Contexto" "Actores y sistemas externos configurables." {
            include participant interlocutor researcher administrator sue openai openrouter embeddings smtp
            autoLayout lr
            title "C1 · Contexto de Turning / SUE"
            default
        }

        container sue "C2-Contenedores" "Procesos y almacenamiento propios. Las dependencias externas se detallan en C1 y en los componentes de la API." {
            include web api database emotionApi
            autoLayout lr
            title "C2 · Contenedores de Turning / SUE"
        }

        component web "C3-Web" "Componentes de la aplicación Blazor Server y sus clientes HTTP." {
            include webAuth webSessions webChat webSurvey webResults webAvatar webClients api
            autoLayout lr
            title "C3 · Aplicación web Blazor"
        }

        component api "C3-API-Experimento" "Acceso, cuentas, ciclo de vida, turnos, lecturas, encuestas y resultados." {
            include web http accounts sessions turns emotionAvatar surveys reporting persistence email database smtp
            autoLayout lr
            title "C3 · API y servicios del experimento"
        }

        component api "C3-API-IA" "Orquestación Human/AI, análisis de texto, filtro RAG y generación con respaldo." {
            include turns orchestration textEmotions guard generation emotionApi openai openrouter embeddings
            autoLayout lr
            title "C3 · API: emociones, filtro RAG e IA"
        }

        component emotionApi "C3-Emociones" "Servicio Python: Turning integra texto; los endpoints de imagen, video y directo son capacidades independientes." {
            include api emotionRoutes textEngine visualEngine mediaServices fusion
            autoLayout lr
            title "C3 · Servicio de emociones"
        }

        styles {
            element "Element" {
                color #ffffff
                fontSize 22
            }
            element "Person" {
                shape Person
                background #17324d
            }
            element "Software System" {
                background #1d5f86
            }
            element "Container" {
                background #237da4
            }
            element "Component" {
                background #e1f0f5
                color #17324d
            }
            element "External" {
                background #64748b
            }
            element "Database" {
                shape Cylinder
            }
            relationship "Relationship" {
                color #475569
                fontSize 18
                dashed false
                routing Direct
            }
            relationship "Optional" {
                dashed true
            }
        }
    }
}
