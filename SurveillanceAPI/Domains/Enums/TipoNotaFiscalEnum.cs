namespace SurveillanceAPI.Domains;
public enum TipoNotaFiscal
{
    Compra = 1,   // NF-e (55): a loja é o destinatário
    Venda = 2     // NFC-e (65): a loja é o emitente
}