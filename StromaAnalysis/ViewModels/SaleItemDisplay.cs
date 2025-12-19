using StromaAnalysis.Core;
using StromaAnalysis.Models;
using System;

namespace StromaAnalysis.ViewModels
{
    public class SaleItemDisplay : ObservableObject
    {
        private long _saleItemID;
        public long SaleItemID
        {
            get => _saleItemID;
            set => SetProperty(ref _saleItemID, value);
        }

        private long _saleID;
        public long SaleID
        {
            get => _saleID;
            set => SetProperty(ref _saleID, value);
        }

        private long _metricID;
        public long MetricID
        {
            get => _metricID;
            set => SetProperty(ref _metricID, value);
        }

        private decimal _quantity;
        public decimal Quantity
        {
            get => _quantity;
            set
            {
                if (SetProperty(ref _quantity, value))
                {
                    OnPropertyChanged(nameof(TotalAmount));
                }
            }
        }

        private decimal _unitPrice;
        public decimal UnitPrice
        {
            get => _unitPrice;
            set
            {
                if (SetProperty(ref _unitPrice, value))
                {
                    OnPropertyChanged(nameof(TotalAmount));
                }
            }
        }

        public decimal TotalAmount => Quantity * UnitPrice;

        public string? ProductName { get; set; }
        public DateTime BatchDate { get; set; }
        public decimal AvailableStock { get; set; }
    }
}