# Toma de decisiones

La prueba pide responder estas tres preguntas de forma independiente a la solución técnica, para evaluar criterio y no la solución en sí.

## 1. Una decisión técnica reciente tomada con información incompleta

**¿Cuál fue la decisión, en concreto?**

Hace aproximadamente un mes, el área de Fiscal solicitó un cambio en los complementos de pago, en el que se tenía que ir poniendo el número de parcialidad y llevar el control de cuántas parcialidades llevaba pagadas, aun cuando ellos no sabían si se podía realizar o si el SAT lo permitía. Se tomó la decisión de investigar tanto en los documentos que emite el SAT como en foros especializados para saber cómo tenía que realizarse, y al encontrar que sí se podía realizar, se tomó la decisión de llevar a cabo el desarrollo y la modificación en el módulo de facturación.

**¿Qué dato específico faltaba (no "faltaba contexto" en abstracto — nombra la incógnita real)?**

La regla de validación del esquema XML del SAT para el nodo de parcialidades y el límite permitido de decimales/redondeo en los saldos insolutos pendientes de aprobación por el regulador.

**¿Cómo acotaste el riesgo de equivocarte (spike, feature flag, despliegue por etapas, plan de reversión)?**

Realicé un spike técnico de 3 días para construir prototipos de estructuras XML/PDF basados en documentación preliminar del SAT y foros especializados. Para evitar retrasos y bloqueos por parte del área fiscal, les entregué estas evidencias visuales y de datos como un contrato de aceptación (visto bueno), aislando el cambio tras una feature flag para no afectar el flujo principal de facturación en producción. Como plan de respaldo, si al final el SAT no timbraba los complementos generados con este diseño, la salida era solicitarle al cliente un ejemplo real de cómo necesitaba el documento, para basar la corrección en un caso concreto en vez de seguir interpretando documentación y foros.

**¿Cuál fue el resultado?**

Una implementación exitosa y a tiempo. Al mitigar la falta de definición con prototipos rápidos, el área fiscal validó el flujo antes del desarrollo final, evitando reprocesos y asegurando el cumplimiento normativo exigido por el cliente sin degradar el sistema operativo.

## 2. Elegir entre dos enfoques técnicos igual de válidos

**¿Cuáles eran los dos enfoques?**

Esperar a que ellos nos proporcionaran los ejemplos y la documentación, lo que tomaría más tiempo, o empezar nosotros mismos con la investigación correspondiente.

**¿Qué criterios concretos definieron cuál elegir (costo de revertir, impacto en el equipo, deuda técnica generada, tiempo al mercado, carga operativa)?**

El riesgo real de investigar nosotros mismos era que lo investigado terminara no siendo lo que realmente se necesitaba, y que ese trabajo se perdiera. La alternativa de esperar al otro equipo era, en ese sentido, la opción "segura": si ellos se tardaban más, el atraso no recaía de este lado porque la solicitud era de ellos. Aun así, elegimos investigar nosotros, aceptando conscientemente que ese avance quedaría registrado como deuda técnica mientras no se tuviera el flujo completo confirmado por el otro equipo — priorizamos avanzar el proyecto sobre cubrirnos ante un atraso que de todas formas no se nos habría atribuido.

## 3. Una decisión técnica que tuviste que revertir o cambiar

**¿Cuál fue la decisión original?**

Migrar los reportes operativos de cartera y cobranza directamente a Power BI, programando una estrategia de actualización automática de datos tres veces al día conectada directamente a la base de datos transaccional en producción.

**¿Cuál fue la señal que evidenció el problema (no lo que "deberías haber visto" en retrospectiva — lo que realmente observaste)?**

Por un lado, alertas críticas de deadlocks y picos de consumo de CPU al 100% en SQL Server durante las horas de actualización, lo que provocó bloqueos en el módulo transaccional e impidió el timbrado de facturas en tiempo real. Por otro lado, una baja adopción por parte de los usuarios operativos, quienes manifestaron resistencia al cambio debido a que la interfaz visual de Power BI limitaba la manipulación analítica masiva a la que estaban acostumbrados en sus herramientas tradicionales de hojas de cálculo.

**¿Qué cambiaste después en tu forma de trabajar, de manera concreta (un cambio de proceso, una verificación nueva, un default distinto) — no solo "aprendí a tener más cuidado"?**

Como contención inmediata, bajé la frecuencia de actualización automática y dejé la información con un día de atraso, moviendo la ejecución a las 00:00 horas para sacarla de las horas pico de producción. Ya con el problema controlado, modifiqué el proceso arquitectónico de entrega de datos implementando un doble estándar técnico:

- **Aislamiento de carga operativa:** establecí como regla que los reportes de alto volumen para usuarios operativos deben ejecutarse bajo demanda mediante un Worker Service asíncrono en .NET que procesa la información en segundo plano sin bloquear las tablas core.
- **Segmentación de herramientas:** restringí el uso de Power BI exclusivamente a tableros ejecutivos y directivos (con datos agregados y no transaccionales).
- **Proceso de diseño:** introduje una fase obligatoria de validación de experiencia de usuario (UX/Data) previa al desarrollo, para asegurar que el formato de salida se alinee con el flujo de trabajo real del equipo operativo antes de cambiar la tecnología.

Como resultado, los deadlocks desaparecieron por completo — también ayudó ajustar la consulta y agregar índices a las tablas involucradas — y los usuarios operativos adoptaron mejor el nuevo proceso.
