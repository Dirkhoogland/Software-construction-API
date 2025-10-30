using System;
using System.Collections.Generic;
using System.Transactions;

namespace Mobypark_api_v2.Models
{
    public class RefundDTO
    {
//Transaction: type/user(hashed)/when
//Amount: int
//Coupled to: string/user
//Processed-by: string/user
//created-at : datetime
//Completed: true/false
//Hash: gegenereerde hash code

        Transaction Transaction { get; set; }
        int Amount { get; set; }

        User User { get; set; }

    }
}
